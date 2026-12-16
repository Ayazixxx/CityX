# Character creator: painting the body

The creator (title screen → create) paints a texture, the **paint atlas**, that the body wears. `CharacterCreator` takes the mouse, `BodyPaint` owns the atlas and the brush, and `PaintAtlas` decides where each body part lives in the atlas.

## The brush is measured on the body (2026-10-10)

The owner reported that "the brush sizes dont scale up naturally": size 1 felt "very choppy ... a line or ovel instead of a pixel or circle", and "the 2nd brush size is way bigger". There were three causes:

- **Size 1 was one texel.** The atlas is stretched unevenly over the body: a limb's row maps the angle around the limb to u and the position along it to v. One texel on an arm was about 1.5 mm around but 8 mm along, so a size-1 dot was a sliver.
- **Size 2 jumped.** From size 2 the stamp was an ellipse corrected per triangle for that stretch, with a floor of 2.75 texels on the short axis. The long axis was multiplied by the stretch, up to about 12 times.
- **Slanted lines were stairs.** At Godot's 64 texels per row, a torso texel was about 4 mm around and 16 mm up, whatever the brush did.

### What it does now

**Texel map** (`BodyPaint.EnsureTexelMap`). Every triangle is rasterised into the atlas through its UVs, so each texel knows where it is drawn on the body and which way it faces there. A texel can be drawn in several places and keeps all of them. At a joint, the hidden rounded end of one tube shares texels with the visible tube over it. When only one place was kept, a stroke down the arm broke off at the elbow. Texels just outside any triangle borrow a neighbour's place, for two passes and only within their own row, so bilinear filtering never blends unpainted colour in at a part's edge. The map is built once per `Bind`.

**Stamp** (`StampSphere`). A stamp paints every texel within the brush's radius of the hit point that faces the brush: the dot of the normals must be at least `FacingCutoff` (-0.2), so a big brush on the front of an arm stays off its back. If no texel is that close, the nearest one is painted, so a tap always leaves a mark. Paint crosses from one part's row to another's by itself, for example over the shoulder.

**Sizes.** The radius is `BrushStepMetres` (7 mm) times the size: size 1 is a 1.4 cm dot on the 2.6 m body, and size 15 is about 21 cm. Every step adds the same amount.

**Strokes.** The creator raycasts every 2 screen pixels along the drag. It lays stamps along the body every 0.3 brush radii (`StrokeSpacingMetres`). If two hits are more than 5 cm apart, the cursor jumped from one part to another behind it, and the two are not joined.

**Mirror.** The mirror tool stamps the same sphere at x mirrored, with the normal mirrored too (`PaintMirroredAt`).

### Finer atlas

`PaintAtlas.ColumnDetail` is 2 and `RowDetail` is 4: 768 × 1792 texels, eight times Godot's 384 × 448.

- A torso texel is now about 2 × 4 mm, and the face about 5 × 3 mm.
- The UVs are fractions of the atlas and did not change. `RowMargin` is still two Godot texels.
- Paint saved at Godot's size (`LegacyWidth` × `LegacyHeight`) still loads in `Decode` and `Adopt`: each old texel becomes a 2 × 4 block.
- The Old Guy keeps his baked skin at Godot's size. He is only worn, never painted.
- A body that is only worn (another player's, or a character on the select screen) compresses its atlas on the GPU (`ShrinkForWearing`): about 1.4 MB instead of 5.5 MB.
- Saved paint is gzip of raw RGBA. A busy body stays well under 200 KB (`BodyPaintTests.ABusilyPaintedBodyStillSavesSmall`). FishNet splits large messages on the reliable channel.
- The pixels are bytes (`Color32`). Undo keeps 24 whole-atlas snapshots, about 5.5 MB each.

## The ends of the limbs and the feet get their own room (2026-11-27)

Owner: "the paint brush appears stretched on certain parts of the body like the feet or around the armpits i believe".

**What was wrong, measured** (`PaintStretchTests.ReportWhereTheTexelsAreStretched`, Explicit: how far one texel reaches across the skin, triangle by triangle). The brush paints whole texels, so a dab is only as round as the texels under it. Each part's row wraps the limb as a tube, u round it and v along it, and past each end of the tube the old v only measured how far along the axis a point was. A flat end has one height all over, so it got one v: the sole, the tops of the shoulders and the crotch came out as fans of slivers from their middles, one texel running right across a sole. Over half of each foot's skin had texels longer than the smallest brush (many with no area at all), and the tops of the shoulders and the underarm the same, the underarm because its skin runs out sideways at one height.

**What it does now** (`PaintLayout`, laid out when the body mesh is built, `FusedBodyMesh.Unwrap`):
- **An end is laid out in rings round its rim** (`CapMeasure`): how far in a point lies from the end's edge, plus how far it has risen past the end, so a flat end has area. Where an end bulges before it curls in (the shoulder over the arm), a rise counts for more, as much as it takes for no skin to fold over other skin (`RiseWeights`, chosen per end by checking every triangle's winding).
- **The foot has its own section** of the leg's row, wrapped round its own axis from heel to toe, so the sole is a band.
- **Under the arm**, a triangle the torso's wrap stretches badly goes to the arm's row if the arm holds it far better.
- **Each row's pieces are sized** to the skin they span, so texels are about as long along every part.
- Feet: from 54% of their skin over 10 mm a texel to about 3%; nothing but the hands has more than 2.5% over 20 mm (`PaintStretchTests.NoPartButTheHandsHasMoreThanASliverOfStretchedTexels`). The hands are as they were: fingers lie along the arm's wrap.

**Saved paint keeps its place on the body** (`PaintLayoutUpgrade`). Paint saved now starts with a mark, "CXP" and the layout's number (`BodyPaint.LayoutMark`); paint without it (every character, design and NPC look made before) is carried over when it loads: each new texel takes the old texel that showed the same skin (the old layout is kept as `PaintAtlas.LegacyCoordinate`, and the body mesh says which skin each texel shows). Old Guy's Godot skin, the hobos' and Squirrel Boy's are carried over when they are built. Test: `PaintLayoutUpgradeTests` (a spot painted the old way on a sole, a shoulder and the chest comes back on the same skin; paint saved now comes back exactly).

The weld of the body mesh now gives every corner at one spot one exact position whatever its UV, and drops slivers with two corners on one spot: triangles moved between rows had left hair-thin gaps (`FusedBodyTests.TheSavedBodyIsOneClosedSurfaceHandsIncluded`).

## The click target is the body as shown

The creator shows the body in a T-pose, but the mesh is modelled arms-down (`BodyRig.RestBindMatrix`). The collider and the brush used to be the mesh at rest, so a click on an outstretched arm went through it. `CharacterCreator.Initialise` now bakes the skinned mesh as it stands and uses that for both. The body holds still in the creator (`Disarm`).

## Brush ring and size keys

A ring the size of the brush follows the cursor on the body (`ShowBrushRing`). It is dark over light paint and light over dark paint, and sits on the body's layer because the creator's camera sees nothing else. Paint tools such as Meccha Chameleon's paint mode show the brush this way. `[` and `]` step the size, and the slider follows (`CreatorControls.Update`).

## Zooming toward the mouse (2026-11-05)

Owner: "scrolling in and out only zooms into the center of the playermodel but can you make it zoom into wherever you mouse is hovering? so you can zoom into the head or feet or anywhere you want to focus". A notch of the wheel moves the camera 15% of the way along the line through what the mouse is over (`CreatorZoom`, `CharacterCreator.ZoomAt`), which leaves that point where it is on the screen. Off the body it uses the upright plane through the body's middle. The camera now comes as close as 0.9 m from the body's middle (was 1.5 m, where the whole body nearly fitted the view), and 45 cm from what it is zooming at. The further in it is, the further off the middle it may be; back at its starting distance it is back in the middle, so zooming out always brings the whole body back. `Zoom` stays as a straight zoom for controllers later. ReDraw has the same zoom, being the same creator. Tests: `CreatorZoomTests`, `CharacterCreatorPlayTests.ScrollingZoomsTowardWhatTheMouseIsOverAndOutBringsTheWholeBodyBack`.

## Turning the body, and the view over and under it (2026-11-27)

Owner: "instead of clicking to drag the character around and have him flipping upside down and stuff. just have his feet stuck to the ground and the ability to rotate him around horizontally. this leaves us with no way to get to difficult to reach parts that you want to draw on so find out another solution for this. like ability to change the camera angle and maybe he lifts his feet up when you want to customize there".

- **The body only turns about its own upright.** A drag beside it (or on it, off the PAINT tab) turns it left and right by the drag's sideways part; its feet stay where they stand (`CharacterCreator.Drag`, the pivot's yaw alone).
- **The drag's up-and-down part moves the camera instead** (`CharacterCreator.View`, `CreatorTilt`): down raises the view over the body, up sinks it under, the same way round the drag used to tip the body. The camera goes round the point of the body's upright line that the middle of the view is on, so whatever is being looked at stays in the middle: zoom onto the head and drag down to see its top, zoom onto the feet and drag up to see the soles. The view stops 75 degrees from level either way, short of looking straight down the body.
- **Under the belt, the belt is not drawn** (`ConveyorBelt.ShowTo`, `BeltOutOfTheWay`): once the camera is under its frame, or under its top inside its sides, the view looks up at the soles through where it was. Beside it and just under its top the frame's side shows, as it should. The body still stands on it.
- **The zoom is as it was.** Its limits and its way home are kept for the camera as it would stand level (`LevelPlace`); the tilt turns that place about the middle point. Zooming while tilted keeps what is under the mouse under it. `TurnToFront` (the belt carrying the body off) levels the view too.
- **Why not a pose that lifts the feet:** a lifted foot can only be one foot at a time, bends the ankle and the leg's skin where it is being painted, and needs a pose for every other awkward place (under the arms, between the legs, the top of the head). The camera reaches all of them with the one drag, on the body exactly as it stands.
- **Not done:** the soles themselves paint badly. The paint atlas gives a foot's sole no area of its own (it is the end of the leg's row, a fan about one point), so a dab on it comes out as wedges (`Logs/CityShots/creator-view-under-the-feet.png`). That was so before, with the body tipped over. The soles are also in the key light's shade seen from under. A controller has no way to tilt the view yet.

Tests: `CreatorTiltTests`, `CreatorViewPlayTests` (dragged every way the body stays upright on its spot; across turns it; down raises the view over the head with the middle of the view staying on what it was on; up sinks it under the feet, the belt goes, a click on a sole paints the foot, and the belt is back when the view is; zooming tilted; turned to front). Pictures: `CreatorViewCapture.RenderTheViewsOverAndUnderTheBody` (Explicit, -Graphics), `creator-view-*.png`.

## Tests

- `BodyPaintTests`: round on a 7:1 stretched surface, size 1 is a dot, equal size steps, an unbroken stroke, no paint through to the back, hidden shared texels, mirror, old saves, and save size.
- `CharacterCreatorPlayTests`: a click on an outstretched arm paints the arm, and the ring has the brush's size. The explicit `BrushCapture` renders `Logs/CityShots/brush-sizes.png`; look at it after any brush change.

## The bucket: the whole body as one, poured over frames

- 2026-10-15, owner: a torso fill left "a white sliver around the neck". The torso and the neck are one surface on the body but two rows of
  the paint atlas; the fill learned to cross from one to the other over the body itself.
- 2026-11-10, owner: "make the paint bucket tool work across the entire body instead separated by limb": every part, not only torso and neck.
- 2026-11-11, owner: "make the paint bucket tool work across the entire body right now head and body our separated. also there is a small
  drop in frames whenever i use the paint bucket tool". A fill from the face never reached the body: the crossings were looked for only from
  texels at the edge of a part's row, and the head's row has none near the neck (the neck's tube goes up into the ball of the head). And the
  "small drop" was the game stopping: a whole-body fill took over a second in the editor (most of it looking for those crossings again on every
  fill), and the snapshot for undo was a fresh 5.5 MB copy, 30 ms, on every click.

How it works now (`BodyPaint.Bucket.cs`):

- **The crossings are worked out once**, on a worker thread as the creator opens (`PrepareBrush` starts it, about 0.75 s in the editor, and
  the first fill waits for it if it is clicked sooner): every other texel along a seam between two parts keeps one texel of the other part
  within 1.2 cm of it on the body, facing the same way; a texel at the edge of its row's paint keeps one of its own part that near on the
  body but far off in the atlas. Shared by every brush on the same body, like the texel map.
- **A fill** spreads outward from the click through the atlas within each part's row and along those links, still only through the colour
  that was clicked, so an outline keeps it inside. About 60 ms for the whole body in the editor (it was over a second).
- **It pours over frames** (`CharacterCreator.BucketMillisecondsPerFrame`, 5 ms of it a frame): the paint spreads from the click over a few
  tenths of a second, and the frame rate holds. A new stroke, undo, redo or saving finishes a fill still pouring first.
- **Undo snapshots** are copied into atlases kept from before, and undo and redo swap atlases rather than copy them: no garbage, 1 ms.

Tests: `BodyPaintBucketTests` (a chest fill reaches every part, a face fill reaches every part, a fill poured a little at a time ends as one
done at once, a fill and its undo make no garbage, an outline keeps a fill inside).

## ReDraw's tools did nothing (2026-10-17)

Owner, with a screenshot of the in-game ReDraw: "the redraw menu is broken, none of the tools work properly", "particularly the eye dropper
tool i noticed wasnt working". ReDraw's panel is built during play (`RedrawCreatorRuntime`), and `ButtonAction`, `CreatorControls` and
`HairColourControls` wire themselves in `Awake` -- which fires the instant a component is added to an active object, before the builder has
said what the button does or which slider is which. So every button woke up as "does nothing" and never listened: the brush/bucket/eyedropper
buttons (stuck on the brush, which is why painting alone worked), the swatches, mirror, eraser, undo, redo, the hue and brush sliders and the
hairstyles. The title screen's creator never had it: it is built in the editor and saved, so its components wake up wired. The overlay is now
built inactive and switched on at the end, as its stage already was. And the eyedropper set the creator's colour behind the panel's back, so
the square, the hue and the preview kept the old colour and the pick looked like it had failed: `CreatorControls` now adopts whatever colour
the creator has. Tests: `RedrawRealInputPlayTests` (a mouse on the real buttons, swatches, sliders, hairstyles, the eyedropper on a painted
spot, the bucket, and the HUD) -- `PlayerRedrawStarterPlayTests` calls the creator directly, which is how this went unnoticed.

## One kit for both creators (2026-10-17)

The title screen's creator (`CharacterCreatorBuilder`, baked in the editor) and ReDraw's (`RedrawCreatorRuntime`, built during play) had
about 500 lines in common, copied by hand, and had drifted (the bug above is what the drift looked like). Both are now built from
`UI/Creator/CreatorKit`: the tool column (`BuildToolColumn`, given the heading, the overlays the tool buttons carry and the two action buttons),
the discard prompt, the prompt parts and the stage's lights. Each creator keeps only what really differs: which body it clones and how,
where its hair and its layer come from, ENTER THE CITY/BACK against SAVE/CANCEL, and the title screen's name prompt. The title scene the
builder writes came out identical, object for object. See docs/CODE_STYLE.md.


## The character list

Five pedestals in the night city from 2026-10-26, the furthest pair dark figures, the next one on the right, a bin on the card. Replaced on
2026-11-11 by the row on the creator's own conveyor belt (docs/CHARACTER_SELECT.md), which keeps the next one on the right and the bin.

## Tabs: SPECIES, WAR PAINT, HAIR, FACE (2026-11-05; SPECIES 2026-12-15)

**SPECIES** comes first on the title screen's creator and is up when it opens (`SpeciesPage`, `SpeciesRows`, `CreatorTabs.First`): a row for each species, the body
changing as one is pressed, the ones still to come greyed. Beside the rows, what the species is good and bad at, for those that have anything. ReDraw has not got it. What it does to the body and the paint: `SPECIES.md`.

The tab for drawing was PAINT until 2026-11-10, then DRAW, and is WAR PAINT since 2026-12-15, when there were premade eyes and mouths to pick
instead (owner: "a "war paint" section of the creator where you can just draw whatever you want"); the code calls it `Paint`. The
title screen's creator has no heading over the tabs since that day (owner: "get rid of the text that says create above paint hair and face");
ReDraw keeps its REDRAW.

Owner: "try to improve upon the UI of the character creation, I think later im going to have a bunch of premade mouths, eyes, eyebrows, etc., for people who dont want to draw. so improve upon that menu start planning for that, make a hair tab on the menus too and make it so it generate an icon of a plain white playermodel wearing the hairstyle instead of selecting a button with the name of the hairstyle".

- **Three tabs** under the heading of the left column, now 232 units wide (`CreatorTabs`, `ButtonAction.Kind.CreatorTab`). One page shows at a time. A page is hidden by its CanvasGroup, never switched off, so every button on it stays wired. The action bar (ENTER THE CITY / BACK, ReDraw's SAVE / CANCEL) stays under every tab. Both creators get the same tabs, as both are built from `CreatorKit`.
- **PAINT** holds the paint tools as before, 38 units lower (`CreatorKit.PaintPageDrop`).
- **The colour pickers** (WAR PAINT's, HAIR's and the pupils' alike, all but the first one class, `SquarePicker`; owner, 2026-11-17): a circle on the colour square where the colour is (saturation across,
  brightness up), filled with the colour, a white ring with a dark line round it so it shows on the pale corner (`ColourMarker`, its pictures
  drawn on waking). It takes no clicks: a drag on the square, starting on the circle or anywhere, moves the colour and the circle with it
  ("i want it in the box where you select your color so i can drag and down and make it a bit darker"; it was first put on the hue slider,
  which keeps its thin handle). The bar under each picker is the colour with its code over it, #RRGGBB (`ColourCodeField`, `ColourCode`): it follows the picker
  whatever moved it, and a code typed into it (six digits or three, with or without the #; only hex digits are taken) picks that exact
  colour on Enter or a click away; one it cannot read puts the old one back. While a box has the keyboard the belt's A/D and T are not
  read (`TypingFocus`). Tests: `ColourCodeTests`, `CharacterCreatorPlayTests.EachColourSquareHasACircleWhereTheColourIsThatADragMoves` and
  `...EachPickersBarShowsTheColourCodeAndTakesOneTypedIn`; picture `CharacterCreatorPlayTests.PickersCapture` (Explicit, -Graphics).
- **HAIR** shows each hairstyle as a picture of a plain white head wearing it, four to a row in a grid that scrolls past four rows (`HairPage`, `CreatorPageKit`). The worn style's tile is framed in gold (`HairStyleTiles`). The hair colour (square, swatches, hue, preview) sits under the styles and hides while bald. The right-hand hair cards are gone (`HairColourPanel` and `HairButtonRow` deleted).
- **The pictures** are baked by CityX/Bake Hair Icons (`HairIconBaker`, batch: `CityX.UIEditor.HairIconBaker.RebuildAndBake`) into `UI/Resources/HairIcons/{style}.png`. It uses the creator's own camera, lights and cel lines, one framing for every style fitted to the largest, a 3/4 view from the key light's side, brown hair and 128 px. A new hairstyle needs a rebake and a title rebuild; until then its tile shows its short name.
- **FACE** is the page of premade parts (`FacePage`, `FacePartChips`; docs/FACE_PARTS.md): chips for EYES, BROWS, MOUTH, NOSE, EXTRAS and BEARD, each with a grid of parts. The eyes and mouths (2026-12-15), the nose (2026-12-16) and the beards are worn at a click; what the species cannot have is greyed. The eyes, the mouth and the nose are put by dragging them on the head; a box round them has knobs to turn and size them, with FLIP and RESET under the parts (`FacePlacing`); their pupils are in a row of their own, the round one, one like the cyclops's, or a pencil; beside the page is a box to pick their colour in, or the pad the pencil draws on (`PupilPanel`). The others have none yet, so each grid says so, and a note points to the WAR PAINT tab.
- **Paint only on PAINT** (`CharacterCreator.PaintEnabled`): on the other tabs a drag on the body turns it and no brush ring shows, so looking at a hairstyle from every side never leaves a stray dot.
- **A click on the eyes or the mouth opens its page** (owner, 2026-12-16: "if you click the eyes or mouth, then the eye tab would pop up or the mouth tab"), from every tab and in ReDraw
  too; a cyclops's iris is its eye (`CharacterCreator.Clicks`, heard by `CreatorTabs`). A press that moves turns the body or drags the part as before. On WAR PAINT a press on a part waits to see
  which it is: moved, the stroke begins where the press was; let go, it was a click and paints nothing (a dot there would lie hidden under the eye).
- **The wheel over the panel scrolls it** and no longer zooms the body.

### Premade face parts

Since 2026-12-15 a premade mouth is part of the head and opens and closes, and premade eyes lie on it and blink: `docs/FACE_PARTS.md`, which also says how to add one. The brush goes on drawing on the round head under them.

Tests: `CreatorTabsPlayTests` (each tab its own page, painting only on PAINT, the ring, the wheel over the grid), `CharacterCreatorPlayTests` (each hair tile its own style, on screen and uncovered, the gold frame, the colour card, the swatches), `RedrawRealInputPlayTests` (ReDraw's tabs and tiles by mouse), `TitleScreenWiringTests` (tabs and pages wired, each tool on its own page), `HairIconTests`. Pictures: `TitleScreenCapture.RebuildAndCaptureSelect` (`creator.png`, `creator-hair.png`, `creator-face.png`).

## Made on a conveyor belt, alive (2026-11-10)

The title screen's creator now stands on a conveyor belt in the sky, and making a character starts on the empty belt and ends with the
body carried off it: docs/BELT_INTRO.md. Two things changed in the creator itself. The body keeps its whole ragdoll (it is the one
that falls), and it can be **alive** (idling) or **holding still** (`CreatorLife`): the brush is built on the pose it
holds still in, and alive the ray finds it as it stands and carries the hit back to that pose (`CharacterCreator.LivePaint`, docs/BELT_INTRO.md).
Only the T-pose button or T lifts its arms. ReDraw is as it was: holding still, no belt.

## Paint finish: metal, plastic, rubber, cloth (2026-12-08)

The WAR PAINT tab has a fourth tool, select (the wand), and a FINISH box beside the tool column with METAL, PLASTIC, RUBBER and CLOTH sliders: what the paint is made of, for what is painted next and for a painted patch picked with the select tool. The sliders were first put in the column, where they pushed the buttons under the PROCEED arrow (owner: "the buttons are now covered"); MIRROR, ERASER, UNDO and REDO are now 26 units tall and sit a little higher, clear of the arrow in a window twice as wide as tall. All of it is in `docs/PAINT_FINISH.md`.
