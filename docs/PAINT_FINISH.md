# Paint finish: metal, plastic, rubber, cloth

Owner, 2026-12-08, after ModNation Racers' creator: "it lets you adjust the shinyness, or "material effect" of the skin color or stickers you placed ... id like to be able to paint yellow teeth and then use the metallic slider to make them shiny ... you can select things you have painted on and adjust their material effect". Transparency was left out for now (their word: "we can hold off on transparency").

First version, built to be adjusted: the owner had not seen it when this was written.

## What the player has

On the creator's WAR PAINT tab (title screen and ReDraw, the same panel):

- **METAL, PLASTIC, RUBBER, CLOTH sliders** (from the hardest shine to none), 0 to 100 each, in a FINISH box just right of the tools, with a line saying what they do with the tool in hand. They mix, as ModNation's do.
- **What is painted next takes them.** The brush and the bucket lay the sliders' finish with their colour. The eraser lays plain paint.
- **Select tool** (the wand, fourth tool). A click on the body picks the patch of one colour under it, found the way the bucket finds what to fill (over the whole body, stopped by any other colour). What is picked flashes until a slider moves; then it stops, so what the slider does is seen (the patch stays picked). Moving a slider changes the picked patch at once. Shift-click adds another patch (teeth dabbed one by one). MIRROR picks the same patch on the other side too. Another tool in hand lets go of it.
- **The bucket pours a finish** over a patch of its own colour: bucket yellow onto yellow with RUBBER up changes only the finish.
- **The eyedropper** reads the finish with the colour, and the sliders follow.
- **Undo**: everything done to one picked patch is one undo.

## How each looks (cel shaded: shapes with edges, no soft sheen)

`View/Shaders/CityXFinish.hlsl`, every number a named `#define` at its top.

- **Metal**: the paint mirrors a bright sky over a darker ground, split by a hard horizon that slides as the body or the camera turns (cartoon chrome), and each light leaves one small bright highlight tinted by the paint. The horizon sits low (`CITYX_METAL_HORIZON_AT`), so what faces the camera mirrors the sky: a small metal detail comes out brighter. White paint is chrome, yellow is gold.
- **Polish, the top half of the METAL slider** (owner, 2026-12-08: "can we make the max metallic shine even shinier"). From 50 up the metal is polished more and more (`CityXFinishPolish`, the `CITYX_POLISH_*` numbers): a white-hot gleam along the horizon over a darker ground, edges that turn white as they turn from the camera, and a bigger highlight with a glow round it, three times white so the game's bloom takes it. The creator's own cameras have no bloom, so all of it is made to read without. What was looked at and left: a matcap picture (one more texture, and it shines the same with no light on it), real reflections from the probes (they are the soft grey of the sky, not a cel shape), and a sparkle sprite over the highlight (a screen effect, for another day).
- **Metal mirrors the real sky and takes the lamps' colours** (owner, 2026-12-08: "can it actually bounce off light ingame or reflect it somehow"; they chose these two of five ways offered). Over its horizon the metal adds the sky's own colours (`View/Lighting/SkyMirror.cs`, two globals set by `DayNightCycle` from the dome's colours, faded at night as the sky's other reflections are and gone under the ground; `CityXFinishMirror`), on its shade side as on its lit one, tinted by the paint so gold stays gold. A lamp's highlight on metal is the lamp's own colour at nearly full strength well out into its reach (`CityXFinishGlint`): by the light that really arrives, a lamp a few metres off left nothing to see. The creator's cameras draw with no sky set (`ClearAirCamera`), which is the shader's own day sky. Seen in the city: `PaintFinishCityCapture` (plain yellow, gold and chrome side by side at noon, dusk, night, and night beside an orange and a pink lamp; `finish-city-*.png`). Not taken: sparkle stars, light thrown onto the street, true reflections of the city.
- **Plastic** (owner, 2026-12-08: "should plastic be a slider or is that look achievable with sliding the metallic slider up a tiny bit", then "go ahead and make plastic"). A little metal is dull metal, not plastic: it brings the mirrored horizon and a highlight tinted by the paint. Plastic keeps the paint's own colour all over and takes one tight, pure white highlight with a crisp edge from each light (the lamp's colour from a lamp, as metal's): a small dot low on the slider (a matt toy), bigger and brighter toward its end, where the edges also take a thin pale line (a glossy figure, a helmet). It keeps the cel line between light and shade. The `CITYX_PLASTIC_*` numbers.
- **Rubber is soft where metal and plastic are hard** (owner, 2026-12-08: "make the rubber more "rubberlike" and the cloth more "clothlike""). What tells rubber from plastic, in every material recipe looked at, is a highlight that is wide, dull and fades out (plastic's is tight, white and edged) and light that seems to go a little way in. So: each light leaves a wide glow with no edge, in a paler tone of the paint, and nothing brighter in the middle of it (it had a small white core near the slider's end, a balloon; owner, 2026-12-08: "rubber is too shiny the rubber effect in mod nation is like an eraser", and of a picture of black rubber with the white spots on it, "get rid of when it turns like white reflective the grey is fine"); the line between its lit and shade sides is a gradient (`CityXFinishSoftEdge`, all on the lit side of the cel line, so a cast shadow is as dark as ever); and its shade side is lifted a little. The first version was a wide white shape with an edge: a vinyl toy.
- **Cloth** has no highlight at all. What games draw cloth by is no shine, light wrapped round past the edge of the shade, a sheen of fuzz at grazing angles, and the weave itself. So: a plain weave of rounded threads, over and under (drawn from the paint's own texels, four to a thread, faded out with distance before it can shimmer); light that wraps a little way into the shade side (`CityXFinishWrap`) over a soft edge; a pale fuzz at the edges and a darker face-on middle, as felt has; and a shade side less dark. The first version was a faint checker that only showed close up, and so much lifted shade that the body lost its form.

ModNation's own sliders are not documented anywhere found; these are from the owner's two screenshots and how such materials are usually drawn. Pictures: `PaintFinishCapture` (Explicit, `-Graphics`) writes `Logs/CityShots/finish-*.png`: every finish on a whole body, teeth picked and made metal, and the creator with its panel.

## How it is kept

- **A second picture beside the paint**, the finish map (`BodyPaint.Finish`, `BodyPaint.Finish.cs`): the atlas's size, red metal, green rubber, blue cloth, alpha plastic (`PaintFinish`). A body that only wears paint has it compressed, with its alpha.
- **What is picked is a third picture**, the creator's alone (`BodyPaint.Picked`, one byte a texel, made when a patch is first picked): the finish map's four channels are its four materials, so the select tool's marks could not stay in its alpha. The shader reads it only where the material's switch is 2 (`PaintFinish.LitAndPicked`) and shimmers what is marked; nothing saves it.
- **No finish, no map.** A body nobody gave a finish (every character before this, every NPC, a graffiti canvas) has no second picture, and its saved paint is byte for byte what it was.
- **Saved inside the paint's own bytes** (`BodyPaint.Encode`): after the RGBA, four bytes a texel, in the same gzip (three in paint saved on 2026-12-08 before there was plastic, which still loads). So everything that already carries paint carries the finish: the save file, the server, other players (`NetworkedPlayerIdentity`), the character select's belt. A game from before this cannot read paint that has a finish and shows the plain skin colour.
- **Worn bodies** (`CharacterIdentity.WearPaint`, the one place saved paint goes onto a played body; `BeltLineup`): the finish map compressed (DXT1, about 0.7 MB) next to the atlas.
- **The shader reads it only where asked**: `PaintFinish.Wear` sets `_FinishMap` and turns `_ClearCoatMask` on. That float is URP Lit's own, inside its per-material buffer and unused by Lit, so CityX/Lit stays in the SRP batcher and gets no new variants. Everything else drawn with CityX/Lit skips the finish on one branch.
- **Undo** keeps the finish map with the atlas once there is one (a second 5.5 MB a step, only for a character that uses finishes).

## Not done

- Transparency (owner: later).
- Hair and clothes: the finish is the body paint's only.
- The select tool has no controller binding (the creator is mouse and keyboard throughout).
- A patch is picked by colour: two touching patches of the same colour are one patch.

## Tests

- `BodyPaintFinishTests` (EditMode): slider amounts round-trip, plain paint makes no map and saves as before, the brush lays and the eraser removes, a picked patch alone takes the finish, saved with the paint and the pick is not, undo and redo, the bucket, plastic saved and read back, and paint saved before there was plastic.
- `PaintFinishPlayTests` (PlayMode, the real title creator): the select tool and sliders are reachable and uncovered, a slider sets what the brush lays and the body's materials are lit by the map, picking, Shift-adding, the eyedropper, one undo per picking, and a body that only wears saved paint wears its finish.
- `TitleScreenWiringTests.TheCreatorsControlsAreWired`: four tools, four sliders, the hint.

## Update: plastic in the shade (2026-12-11)

Owner: "im trying to create the plastivore but even on plastic100 it doesnt look noticeable enough ingame especially when you are in
shade". Plastic had a highlight from each light and a thin edge line, both gone where no light strikes. It has a **glaze** now
(`CityXFinishMirror`, the `CITYX_PLASTIC_GLAZE_*` numbers): what turns the eye's line up toward the sky shows the sky as a pale,
crisp-edged cap (the top of a head, shoulders, the tops of the feet), over the paint and not tinted by it, by the sky's own colours
(`SkyMirror`), so it is there in shade and fades at night as metal's mirror does. The edge line starts at 30 of the slider (was 50), is
wider and paler. With the shade's fill raised the same day (docs/LIGHTING.md) a body in the shade is also simply brighter. Pictures:
`LightingAuditCapture` (`audit-*-bodies-noon-sun`, `-shade`: plain, plastic 100, metal 100, in pink).
