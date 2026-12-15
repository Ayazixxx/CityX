# Lighting

Researched 2026-10-05 (Unity 6 URP 17). Findings that drove the choices:
- **Hardware ray tracing is HDRP-only.** URP has none, and its GI answer (Adaptive Probe Volumes) needs baked data, which a streamed procedural city cannot have.
- So the honest wins inside URP are sky-driven ambient and reflections, better shadow resolution where it is seen, and AO.

Done:
- **Trilight ambient** (DayNightCycle.Apply): more, bluer light from the sky above, the base colour at the horizon, a darker warm bounce from the street
  below, instead of one flat colour. Same average brightness; roofs, undersides and the two sides of a street now differ.
- **Reflections from the real sky**: default reflection = skybox, re-captured with DynamicGI.UpdateEnvironment every 3 s, so glass and wet streets reflect
  the actual sky at the actual time of day.
- **4 shadow cascades** (was 2), splits 4% / 12% / 35% of the 260 m distance: crisp shadows near the player.
- Already in place: soft shadows, 4096 map, SSAO, Neutral tonemapping, bloom.

## The city's air (2026-10-09, "implement all the lighting stuff that makes the other cities look better")

The reference cities (Megacity, the Unreal city demos) read as big because of **aerial perspective**: the street is sharp, towers a few blocks off are
paler, the far skyline melts into the sky. Ours had a flat linear fog wall at 150-380 m that only hid the end of the streamed city.

- **Haze pass** (`View/Shaders/CityXHaze.shader`, `View/Lighting/CityHaze.cs`): exponential height fog as a URP Full Screen Pass renderer feature, before
  post-processing, reading depth. Closed-form optical depth (Wenzel 2006 / Unreal's exponential height fog), no ray marching. Density 0.0015/m at street
  level, thinning by e every 150 m up; a storm makes it 3.5x thicker.
- **The haze is the colour of the sky in the direction you look** (the dome's own gradient, from `_CityXHazeSkyTop` and the horizon), brightened toward
  the sun. A far tower fades into exactly the sky behind it instead of into a pale wall.
- **Sky pixels** get haze only at and below the horizon (a 10 degree band), which closes the "angle problem" the old fog could not: from a roof or a
  jetpack you no longer see the dome's ground half past the edge of the streamed city.
- **The streamed-city edge** still comes from `RenderSettings.fogStartDistance/fogEndDistance` (the storm and the intro's cloud fall drive those): the haze
  fades to all-sky from halfway between them to the end. The built-in fog is switched **off** while the haze draws (`DayNightCycle.HazeDrawn`).
  **2026-10-15:** the distances are 600-2200 m now, the end at the edge of the skyline tier (`docs/RENDER_DISTANCE.md`): the far city melts into the sky
  over its last 800 m instead of stopping at 690.
- `HazeSetup.EnsureFeature` (run by the scene builder) puts the pass on both the PC and Mobile renderers. Globals are cleared in `DayNightCycle.OnDisable`
  so the title screen never inherits the city's air.
- **Grade**: split toning (shade a touch cool, sunlight a touch warm), stronger bloom (threshold 0.95, intensity 0.5) so lit windows glow at night.
  **ACES was tried and reverted**: it turned every shaded street canyon dark navy and drained the facade colours. Neutral stays.
- Capture gotcha: the capture tests load the city scene additively, so the *test* scene's render settings apply. `BuildingShapeCapture.UseTheScenesAir`
  sets the city's fog distances first, or the haze edge lands at Unity's default 0-300 m and everything looks fogged.

**Cel shading** (2026-10-24): every light goes through a cel-shaded version of itself and black lines are drawn round everything; see
`docs/CEL_SHADING.md`.

Next candidates: tune SSAO radius/intensity against the new ambient, a screen-space reflection renderer feature for wet streets, volumetric light shafts
(a custom renderer feature), light-layer split for the sun vs window lights, emissive window glow with bloom thresholds. `LightingCapture` (Explicit, -Graphics)
renders four times of day to Logs/CityShots/light-*.png.

## Update: clear air round the player (2026-10-09)

"I don't want to be walking around the whole game in fog." The haze now has a clear bubble round the camera: none at all within
`CityHaze.ClearRadius` (25 m), fading in smoothly to full thickness at `CityHaze.FadeInEnd` (120 m). The street you stand in is crisp; the haze
only shows on what is genuinely far. The streamed-city edge fade (and the storm and intro-fall fog distances) are unchanged.

## The night (2026-10-09 lighting pass)

"The lighting really doesn't look good ... looking from outdoors during nighttime. Research ... city lighting at night time and implement what you
learn." Research (game night-lighting write-ups, the RenderHub lighting guide the owner sent, real night photography): night should **feel dark
without being dark** -- a dim, cool fill and a moon strong enough to be the key light that gives the city its shape and shadows; **warm practical
lights against the cool dark** are the contrast a night scene is made of; scant lights (a lit doorway, a lit room) say more than many; fog pushes
the background back. What changed:

- **Moon** (`SkyCycle.MoonIntensityPeak` 0.13 -> 0.3, colour a paler blue 0.70/0.78/1.0): it lights and shadows the streets now; the night is no
  longer one flat navy.
- **Stars** (`CityXProceduralSky.shader`, `_StarEnergy` driven by DayNightCycle: the square of the dark, hidden by overcast): hashed cells of sky,
  most stars faint and a few bright, a little twinkle, faded towards the horizon. With nine buildings in ten dark, the sky over this city is starry.
- **Night grade** (`CityNightGrade.asset`, a second global Volume whose weight is 1 - daylight): +0.7 stops of exposure over the day grade (eyes
  adapt), saturation -12, contrast +12, the darkest shadows a little blue and highlights warm (balance +25: a first try with strong blue split
  toning turned every lit room cold blue). The day grade is untouched.
- **Road paint is lit** (URP Lit, was Unlit): crossings no longer glow white in a dark street.
- **Lamps over powered doors**, **clear glass on real rooms**, **lit rooms that cannot shine through walls**: see ROOM_LIGHTS.md.
- Not done: no street lamps (removed 2026-09-04 on request: "they look bad and are clipping into the ground"); lit rooms beyond the full-detail
  radius (8 chunks) show nothing (far chunks have no rooms) -- a far lit window could be added to the far shell if it is missed.

## Update: night is Minecraft-dark (2026-10-09, same day)

Owner, on the moonlit night above: "at nighttime it needs to be darker ... get rid of this greyish hue that appears when you distance yourself
from light", "it should be almost pitch black at night like minecraft", then "I don't want it any darker than minecraft". So:
- **The grey glow was mostly reflections.** The sky's reflection map is captured once (in daylight), so every window and wet street reflected a
  daytime sky at midnight. `RenderSettings.reflectionIntensity` now follows the daylight down to `DayNightCycle.NightReflection` (0.03).
- Moon 0.3 -> 0.06 (its disc kept bright with `MoonDiscGain` 20), night sky energy 0.15 -> 0.05 (the haze takes its colour, so the far city no
  longer fades to grey), dark rooms 0.92 indoor shade, night grade without the exposure lift, desaturation, contrast or toning.
- **Ambient colours are gamma**: Unity squares them on the way into the lighting (a 0.04 colour lights at 0.003). `AmbientNightEnergy` 0.65 is
  what leaves a faint navy glow on every wall, so streets and buildings stay just readable, as in Minecraft.
- Character skin and hair are matte (`CharacterSkin.MakeMatte`: gloss 0, no specular highlights): their sheen caught every lamp at night.
- Tests: `NightLightingTests.AwayFromItsLampsTheNightIsAlmostPitchBlack`, `TheCharacterAndItsHairHaveNoShine`.

## Ray tracing: why not, and what instead (researched 2026-10-09)

- Unity's built-in ray tracing (RT shadows, reflections, GI, path tracing) exists only in **HDRP**. This game is on **URP**, which has none.
  The low-level ray tracing API (RayTracingShader on DX12) could be driven from a URP renderer feature, but every effect would be ours to
  write, denoise and keep fast, and players without an RTX-class GPU would need a fallback anyway.
- **HDRP is not the way**: Unity's [Render Pipelines strategy for 2026](https://unity.com/topics/render-pipelines-strategy-for-2026) puts HDRP
  in maintenance (no new features) and names URP as where the investment goes, including "new beautiful 3D lighting runtime capabilities for
  dynamic and procedural worlds". Porting would also mean rewriting every custom shader (facade, glass, haze, sky, window light) and retuning
  the look, for a heavier renderer.
- **Alternatives that work in URP today**: screen-space global illumination (open source
  [UnitySSGIURP](https://discussions.unity.com/t/open-source-screen-space-global-illumination-for-urp/952599), Unity 6; commercial Radiant GI),
  screen-space reflections from the same author, and what this pass already does by hand (bounce lights, per-surface sky occlusion). Screen-space
  GI only bounces light from what is on screen, so it suits lit rooms and lamp pools; it cannot see round corners. A candidate for the next pass.

## Light shafts (2026-11-06/07)

Owner, 2026-11-06, of the graphics ideas offered: "lets try 1 2 3 and 5 leave 4 for later" (1 bounced light, 2 wet reflections, 3 light
shafts, 4 neon signs, 5 contact shadows). Contact shadows were built first and taken out again: the sun's shadows are already sharp near
things (4096 px, four cascades), so a screen-space contact shadow pass changed a few hundred pixels of a frame.

The light shafts (`LightShaftsFeature`, `Shaders/CityXLightShafts.shader`, set up by `LightShaftsSetup`) trace the air along each pixel's line of
sight in 24 steps, each asking the sun's shadow map whether the sun reaches it: the air in the sun glows more, the air in a tower's shadow less
(only where there is haze). Kept subtle on purpose: the first version washed the city out, the second turned it blue-black (it took away
more than the haze had added). Now the darkening is capped at a quarter of the picture.

Cost (docs/GRAPHICS_SETTINGS.md): traced at full size through URP's soft shadow filter they took 2.5 ms of a frame at 2560x1600; one hardware
shadow comparison a step did not help by day (the 4 million pixels' scattered shadow-map reads were the cost) but stopped them running by
moonlight; traced at half the width and height and laid over the picture, 1.2 ms by day. With the sun under the horizon the feature adds no
pass at all. Settings > GRAPHICS > LIGHT SHAFTS switches them off.

Pictures: `TrafficCapture.RenderTheLightEffects` (the real city, morning and afternoon, down a street toward the sun and from 60 m up) and
`RenderTheLightEffectsInTheSun` (a low sun behind a row of pillars), each `gfx-*-off.png` and `-on.png`.

## Wet reflections (2026-11-10)

Idea 2 of that list: docs/WET_STREETS.md.

## The night sky is a blue-black gradient (2026-12-01)

Owner, with a cartoon city under a full moon and a night skyline seen from a train: "make the sky a blue black gradient like this instead of
just dark". The night dome was the night air's own near-black (sky energy 0.05), so the sky read as no colour at all.

- **The dome has its own night** (`SkyCycle.DomeHorizonNight` (0.015, 0.03, 0.22), `DomeTopNight` (0.005, 0.010, 0.05), `DomeEnergyNight` 1):
  a deep blue at the horizon going up to blue-black overhead, the gradient spread over the whole sky (`DomeCurveNight` 0.5: a third of the
  way to black ten degrees up, half at thirty, nearly all at sixty; the day's 0.09 kept the colour to the sky's foot). Through dusk it turns
  from the day's blue through the sunset's purple to it. By day the dome is the air's own, exactly as before (`SkyCycleTests`).
- **The air stays dark**: the haze, the fog and the camera's clear colour keep the near-black night, and so does the fill light, so the city
  stands as dark shapes with lit windows against the blue, as in the references, and the "greyish hue" of a lit night haze does not come back.
- **The horizon goes down to black.** The first day's horizon blue (0.10, 0.17, 0.56), with the haze opened onto it, read as "the light blue
  visible at the bottom": "it should be dark blue all the way to the bottom and get darker maybe even to black like the example image". The
  horizon blue is a darker, purer one now, and the haze's band over the horizon (the last ten degrees) takes the sky's foot down to the
  near-black night air, as it did before the dome had a night of its own: the deepest blue sits a little up the sky, the horizon is black
  behind the dark city, as in the reference.
- Pictures: `NightSkyCapture` (`nightsky-midnight-*`, `nightsky-late-dusk-*`, `nightsky-noon-*`, from the street, over the roofs, straight up).

## The shade, the sun's path, daylight indoors, lamps kept to their rooms (2026-12-11)

Owner: "i really dont like the way the ligthing works in this game as a hole if feel like it leaves a lot of darks spots where you dont
want them as well as lighting passing through walls showing where it should be dark", "both indoor and outdoor lighting is flawed",
"sometimes feel too bright at times as well", and of a Plastivore's paint, "even on plastic100 it doesnt look noticeable enough ingame
especially when you are in shade". "research how modern day games handle lighting and improve upon ours".

### What other games do, and what it means here

- **Drawn and cel-shaded games hold the shade at a colour, not at the dark.** Genshin's character light is an N.L split with the shade a
  tint of the paint ([breakdown](https://adrianmendez.artstation.com/projects/wJZ4Gg)); Heart Machine built Hyper Light Breaker so that a
  body stays cel shaded "in any lighting", crediting Genshin for bodies that read in full shadow
  ([interview](https://www.creativebloq.com/3d/video-game-design/crafting-the-environment-design-of-hyper-light-breaker)). Ours had the
  shade at Godot's dim blue fill, made for a sun that shaded smoothly: with the cel look, about four tenths of the lit side on the screen.
- **Indoors, engines without baked or traced light fake it by hand**: a separate, dimmer skylight indoors, unshadowed fill lights on a
  time-of-day curve, values changed by volumes as the player goes in and out
  ([Unreal forum](https://forums.unrealengine.com/t/lighting-interios-with-fully-dynamic-lighting/387925),
  [Godot's "faking global illumination"](https://docs.godotengine.org/en/stable/tutorials/3d/global_illumination/faking_global_illumination.html)).
  The room flag on our surfaces and the lit rooms' boxes are that, and stay.
- **Every modern game adapts its exposure** to where the eye is (HDRP's and the old post-processing stack's auto exposure; URP has none,
  it is only [on Unity's roadmap](https://activation.unity3d.com/roadmap/221-automatic-exposure)). Done here for rooms alone, as light
  and not as a grade (below): the grade's exposure is already the rain's and the night's to move.
- **A light with no shadow shines through walls**, in every engine; the answers are a shadow on it or a volume it is kept to
  ([Unity forum](https://discussions.unity.com/t/point-lights-bleeding-through-walls/826464),
  [Unreal forum](https://forums.unrealengine.com/t/light-going-through-walls/2696930)). We know every room's box already.

### What was wrong, found by rendering (`LightingAuditCapture`)

1. **The sun stood straight overhead at noon.** No wall in the city was ever in the sun at midday, only the ground and the roofs.
2. **A sun or a moon under 20 degrees cast no shadows at all** (to be rid of very long ones): for the first and last fifth of every day
   its light went through every building, onto streets and into rooms that should have been in shadow.
3. **The shade was murk**: what the sun did not reach was a seventh as bright as what it did (four tenths on the screen), outdoors and in.
4. **A room by day was a cold blue box**, the open sky's blue on its floor and the ground's brown on its ceiling, as dim seen from inside
   it as from the street.
5. **Ceiling lamps shone through partitions.** Only the four nearest the eye have a shadow map; with a storey of rooms lit, the rest lit
   the floor and walls of the dark room next door.
6. **Plastic showed only where a light struck it**: nothing in the shade told it from plain paint.

### What changed

- **The sun's path leans** (`SkyCycle.NoonElevationDegrees` 64, `TowardBody`): walls that face it are lit at midday, streets get sun
  patches and shadows that move through the day, and the sun comes in at windows. The moon's the same. Noon is as bright as it was.
- **Shadows whenever the sun or the moon is up.** The light itself never comes from lower than `SkyCycle.LowestLightDegrees` (14), so
  no shadow runs on for ever (`LightRotation`); the disc in the sky, the haze and the light shafts go by where the body really is.
- **The shade is a colour** (`AmbientDayColour` (0.62, 0.74, 0.98), `AmbientDayEnergy` 0.8, was 0.3 of a deeper blue): the shade is 0.29
  of the sunlit side as light, about six tenths on the screen. The sun is 1.9 at noon (was 2.4), so the sunlit side is no brighter than
  it was. The night is untouched (the owner's "almost pitch black ... like minecraft" stands).
- **Daylight indoors** (`CityXIndoorDaylight`, CityXToonLighting.hlsl): the sky's light evened out, all but greyed and a little warm,
  on every surface marked indoors, and on bodies while the eye is in a room (`_CityXEyeIndoors`, from the camera's room measure through
  `CurrentSky.EyeIndoors`).
- **The eye opens to a room by day** (`DayNightCycle.IndoorShadeFor`): seen from the street a room keeps 0.35 of the sky's light, to an
  eye inside it 0.7 (`IndoorShadeDayFromIndoors` 0.3), easing over about a second in and under half a second out. The street through the
  windows stays as bright as it is. Not at night.
- **A room's lamp lights its own room** (`CityXKeepLampToItsRoom`): each ceiling lamp and bounce carries its room's place among the
  shaders' boxes in six rendering layers (`CityLightLayers.MarkRoom`, named "Lit Room 1" to "32" in the project's rendering layers, which
  URP needs to pass them on). In its room nothing changes. Out of it, it lights only by its shadow map (the nearest lamps': through the
  doorway, with a shadow's edge), and with no map not at all. The same on bodies: one in the street under a lit window is no longer lit
  through the wall.
- **Where there is no wall a room's light goes on** (2026-12-14; owner: "there are parts of buildings where the light just cuts off when it
  shouldnt"). An office's aisle and the desks beside it, or a warehouse's aisle and its halls, are rooms of their own on the plan with no
  wall between them, and both the lamps and the bounced light stopped dead on the plan's line. `RoomLightPlan` now knows the room's other
  legs, the rooms it is open to (and the ones open to those) and where the openings are (`RoomLighting.Openings.cs`, from `FloorPlan.Open`);
  the shaders let a lamp through to them, and the bounced light fades over `RoomFill.Spill` (9 m) from the opening. Doorways and walls are
  as they were. Where two lit rooms meet, the brighter bounced light counts, not the sum. `OpenFloorLightCapture` renders it.
- **Plastic has a glaze** (CityXFinish.hlsl, `CITYX_PLASTIC_GLAZE_*`): what turns the eye's line up toward the sky shows it as a pale,
  crisp-edged glaze, whatever lights the surface, and the edge line starts lower on the slider and is wider. It fades at night as the
  metal's mirrored sky does.

Measured on `LightingAuditCapture` (Explicit, `-Graphics`, names its pictures with `CITYX_SHOT_TAG`: `Logs/CityShots/audit-<tag>-*.png`;
`before` and `sun4` are the two states): the street and a shaded wall at noon, three painted bodies (plain, plastic, metal) in the sun
and in the shade, dusk, night, a building with no power by day and night (door from both sides, rooms, stairwell), and in one with
power a lit room, the dark room beside it, and the one dark room of a storey with every other room lit.

### Not done

- **The night is as dark as it was.** If it is among the "dark spots", it is two numbers (`AmbientNightEnergy`, `MoonIntensityPeak`).
- **Exposure that follows the whole picture** (a meter on the frame): only rooms by day adapt. Looking out of a dark doorway the street
  is as bright as ever, which is what an eye sees too.
- **A room with no window is as light by day as one with three.** The plan knows which rooms have outer walls; the shader does not yet.
- **A lit room is as bright as it was** (its lamps and bounce). If "too bright" is a lit room, `RoomLighting.FloorLight` is the number.
- Lamps other than the rooms' (a carried torch, a spell's glow, a muzzle flash) still light through walls: they have no room.

## The day's sky is a real sky's blue (2026-12-15)

Owner: "can we make the sky during daytime a more pretty shade of blue it looks a bit greyish. make it like the real world blue sky". It was Godot's:
one middling blue from a few degrees up to the zenith, over a grey-white foot. Now (`SkyCycle`) it is a strong, clean blue
(`SkyTopDay` (0.04, 0.38, 0.95)) that stays blue nearly to the rooftops (`SkyGradientCurve` 0.2, was 0.09), over a horizon that is blue itself (`SkyHorizonDay`
(0.40, 0.69, 1.0)); far buildings fade into that, a little bluer than before. The first version lightened all the way down, as a real sky does, and was
too pale (owner: "did you make the sky whiter? i wanted it bluer"): between towers it is the low sky that is seen. **A low sun keeps the old sky** (`LowSunTop`, `LowSunHorizon`, `LowSunGradientCurve`), so the sunsets are
as they were; the night is its own. The haze takes the same colours and curve (`State.SkyCurve`). `NightSkyCapture.RenderTheDaySky` renders it.
