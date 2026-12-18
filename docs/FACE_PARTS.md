# Premade face parts

Owner, 2026-12-15: "we will make a bunch of eyes, nose, mouth, etc options ingame that looks good on the playermodel, and can be animated like the
eyes look around and the mouth opens ... but we would also have a "war paint" section of the creator where you can just draw whatever you want".
So a face is made of parts that move, and drawing stays exactly as it was, over them or instead of them: a player who picks no part has today's
blank head.

**Built: the mouths, the first eyes and five noses.** Brows and extras are to come. An earlier plan of flat pictures laid over the paint was dropped with this
request (it is in git, this file before 2026-12-15): a picture cannot open.

## The owner's rulings

- Mouths go **inward**, hardly out of the face at all, and open by a jaw. Most will be small.
- **Slit**, the first: a horizontal line, no teeth, a slit that opens; a bold line when shut. For every species.
- **Grin**, from the lizard person's first model: rests **open and smiling**, and shuts from there to a smile line, "a slight black line" left.
  For every species but a robot and a cyclops (owner, 2026-12-18: "make the lizard mouth available for every race besides eyeball and robot").
- **Eyes**, the first: "a perfectly round circle white another circle inside in the center. make it so you can adjust the location of the eyeballs and
  it is synced up with both left and right eyeballs. make the eyes animated i guess with just a blink for now". For humans, plastivores, robots and
  lizard people. (The black edge round the white and the sizes are mine.)
- **Pupils**: "in the eyes tab put pupil options below it and have just be the circle one for now and a pencil icon for draw your own and make a draw
  your own pupil system"; then "make one of the pupil options a more detailed round pupil like the one the cyclops has and make it so there is a hue
  selector for pupil color". (That each pupil keeps a colour of its own, and the detailed one begins in the cyclops's blue, is mine. That a drawing may cover the whole white, and is the same way round on both eyes, is mine.)
- **The slanting eye**, off a drawing of the owner's: "make an eye option that is something like this shape and make a blinking animation for it". A straight
  upper lid, slanting down to the nose, and a round belly deepest towards the outside.
- **The nose**, 2026-12-16: "can you also add the nose from the original lizard model i sent as a nose option? its just like two slits pretty much". (That every
  species with a face can have it, that it is dragged and sized as the mouth is, and that a click on it opens its page, is mine.) Then, over a picture of a skull-like
  face: "can you make this sliced off/animal looking nose as a nose option in the game". (Its name on the tile, SLICED, is mine.) And
  "can you make a basic human nose option fitting the games artstyle". (That it stands out of the head, in the head's own skin, is mine: the other two are holes, but a nose
  that is drawn on is gone from the side. So are its shape, its size and its name, HUMAN.) Then: "im not 100% sure the noses
  should be all 3d like that maybe a tiny bit 3d but idk. dont remove it for now but make a flat version and a less 3d version ... its not like noses are so cool we needed to have
  those be the only 3d facial feature". So the three are side by side until the owner has chosen. (FLAT and LOW are my names. I told the owner flat is the one I would pick: the
  eyes and the mouth look drawn on.)
- **Putting them**: "get rid of the height and apart slider and just make it so i can hold click and drag it around wherever i want, and some way to rotate it
  as well as flip it. whatever you think would be best and most user friendly. also add ability so adjust move mouth up or down and adjust mouth size", then
  "make it so you can adjust eye size too". (The box with its knobs, FLIP and RESET, and how far each goes, are mine.)
- Teeth are ivory for now. "later we are going to add the ability so select the color of everything you have selected, so eye color, pupil color,
  teeth color, etc.": so every part's colours are its own on the save and on the wire from the start (`FaceLook.Teeth`). The pupil and the white of the eye have pickers (below); the teeth have none yet.

## What is where

| What | Where |
|---|---|
| What every kind has: a key, a name, who can have it | `Core/FacePart` |
| Which mouths there are, which eyes, where on the head eyes can be, which pupils, and which noses | `Core/Mouths`, `Core/Eyes`, `Core/Pupils`, `Core/Noses` |
| What a character chose, as saved and sent | `Core/FaceLook` (`CharacterSave.Face`) |
| A mouth's shape, shut to open | `Character/Body/MouthShape`, read from `Character/Resources/Faces/<key>.bytes` |
| The colours of all the parts, one material a face | `Character/Body/FaceColours` |
| How far open it is from moment to moment (plain, tested) | `Character/Body/MouthMotion` |
| The mouth a body wears | `Character/Body/FaceMouth`, on the head's object |
| The outline of each pair of eyes, and where its lids meet | `Character/Body/EyeOutline` |
| An eye's shape, open to shut | `Character/Body/EyeShape` (made in code from its outline) |
| A mouth slid up or down the head and sized | `Character/Body/MouthShape.Placing` |
| When they blink (plain, tested) | `Character/Body/EyeMotion` |
| The eyes a body wears | `Character/Body/FaceEyes`, on the head's object |
| A nose's shape, and the nose a body wears | `Character/Body/NoseShape`, `FaceNose` |
| The nose that stands out of the head: its skin and its nostrils | `Character/Body/RaisedNose` (made in code) |
| The same nose in a few flat lines | `Character/Body/DrawnNose` (made in code) |
| What is dark of any nose, as it is made: ovals, lines and pieces lying on the head | `Character/Body/FaceInk` |
| A drawn pupil: the strokes, undo, how it is kept (plain, tested) | `Character/Body/PupilDrawing` |
| The detailed pupil in a colour | `Character/Body/IrisPupil`, its picture from `SourceArt/Eyes/iris_pupil.py` |
| An eye whose pupil is a picture, drawn or detailed: its material, one for every body alike | `Character/Body/EyePicture` |
| What the creator's own body has its eyes drawn in while they are changed | `Character/Body/EyesInMaking` |
| Putting a whole face on a body | `Character/Body/FaceParts.Wear` |
| Choosing them | `CharacterCreator.Face`, `UI/Creator/FacePage`, `FacePartTiles`, `FaceIcons` |
| Putting the eyes, the mouth and the nose by the mouse, on the head | `CharacterCreator.Placing` (what is held), `.Eyes`, `.Mouth`, `.Nose` (what that does to each) |
| The box round them, its knobs, FLIP and RESET | `UI/Creator/FacePlacing`, `FaceBox`, `FaceKnob` |
| Choosing, colouring and drawing a pupil | `CharacterCreator.Pupils`, `UI/Creator/PupilPanel` (the boxes), `EyeBoxTabs` (which is up), `EyeWhiteControls` (the white's colour), `PupilColourControls` (the pupil's colour), `PupilPad` (the round pad), `PupilColours` (the pad's brush) |
| Where the shapes are made | `SourceArt/Mouths` (Blender, headless) |

## The head with a mouth

The plain head is a sphere. A head with a mouth is **the same sphere with a hole in it**: its skin goes round the hole, and behind the hole are the
dark and the teeth. It is one mesh with two materials, the head's own (so the paint, the scales and the metal are on it as before) and one for what is
inside.

- **No bones.** The shape is kept as 25 heads from shut to open, made the first time they are drawn and shared by everybody with that mouth;
  moving the mouth is giving the renderer another of them. A crowd with mouths costs no skinning and no garbage.
- **The skin stays on the sphere** while the jaw moves: each point is kept as an angle round the axis from ear to ear, so it slides round the head
  instead of cutting through it. Helmets, masks, hair and beards therefore still fit.
- **At rest the paint lies where it does on the plain head.** So the creator's brush and its click target go by the plain head
  (`FaceMouth.PlainHead`), and a drawing does not shift when a mouth is put on or taken off. As the jaw opens, paint on the chin moves with it.
- **The slit shut is a line 1 cm thick** (owner, 2026-12-16: "make the flat mouth thinner when closed"; it was 1.6). At 0.6 its middle was thinner than a pixel at
  the creator's first zoom, and only its two ends were drawn.
- The rounded lip and everything behind it is dark (a white lip showed as a hair-thin white ring round the open slit).

### Put elsewhere

A mouth can be slid 25 degrees down the head and 30 up, and made half as big or nearly twice as big; the grin, which goes from cheek to cheek, only a quarter
bigger (`FaceLook.MouthUp`, `MouthSize`, limits in `Mouths`). It is a hole in the head's skin, so the skin has to come along: **the band of the head it is in is moved and
stretched whole**, and what is over and under it gives way, less and less to the crown and to under the chin. (Pulling the skin by how near the mouth it is, the first
try, folded it.) The limits are the furthest it goes with no skin folded at any step; `MouthTests` holds every end of them to that. The paint stays where it is
on the head. Each mouth that is put somewhere has meshes of its own, so the creator fits them in one shape while it is dragged (`MouthShape.Own`).

## What moves it

Everything that moves a mouth is known on every machine already, so only **which** mouth it is gets sent:

- the player's **voice** in voice chat, louder is wider (`PlayerVoiceCapture` for their own body, `VoicePlayback` for a copy). An open microphone in a
  quiet room does not count as talking;
- **striking** with fists or a sword, and **being struck** (`PlayerAnimationDriver.Fought`, raised for the owner and for copies). A slit opens, a grin
  bites shut;
- **a drink** poured into it: held wide open for as long as it pours, whatever else happens, and one open already is left so
  (`FaceMouth.Drinks`, `OpeningOn`; docs/PHIZZ_CAN.md "Poured into the mouth");
- **death**: the jaw hangs slack;
- being **chosen** in the creator: it opens once, or shuts once, to show that it does.

A cut-off head keeps its mouth and a burst one's teeth fly with it: both are the head's own mesh.

## The eyes

Two whites with a black edge, lying on the head 1.5 mm off it, round or slanting. They are drawn **over the head**: a circle on the ball, so it looks
round from in front of it wherever it is put. An outline (`EyeOutline`) is cuts from lid to lid, along the lids: where the white begins and ends on each, the
edge outside it, and where the shut lids meet. The slanting one was measured off the owner's picture; its other eye is its mirror image.

- **The lids are the head itself.** Shutting, the disc and its pupil are covered from above and below until a thin black line is left, sagging a
  little (the slanting one's lids meet along its slant); what comes instead is the head's own paint, scales or metal. So the lids always match, and nothing of the eye itself moves in a blink.
- **Eleven steps from open to shut**, each a mesh made when first drawn and shared by every eye in the game that is as big: the two of a round pair are the same one,
  turned to their places. They are never thrown away, so a cut-off head can go on showing the one it had.
- **Where they are is one place for both**, mirrored: how far apart and how high, in half degrees, how far turned, how big, and whether flipped, as whole numbers on the save and the
  wire (`FaceLook.EyesApart`, `EyesUp`, `EyesTurn`, `EyesSize`, `EyesFlipped`; 0 is as they are first put). They go from one on the other in the middle to beside
  the ears, and from under the chin to the crown; two that meet lie one over the other cleanly. From two fifths of the first size to twice it; the black edge is as
  wide on all.
- **In the creator** either eye is dragged on the head and the other does the same; only while the EYES page is up, and a drag beside them turns the body as always.
  The eye has a box round it with two knobs: the one over it turns them (it settles on upright and on quarter turns), the one at its corner sizes them. FLIP and RESET are under the parts. A round eye has no
  knob to turn it, as nothing would show. The mouth has the same box on its own page, with the knob for its size. The knobs keep off the box by a distance on the
  *screen*, and turning and sizing are measured there too: the head is small until it is zoomed in on, and a knob that lay on it covered what it was for.
- **They blink** every 4 to 12 seconds (the owner's numbers), now and then twice, each body in its own time. Nothing about a blink is sent: which blink a copy makes does
  not matter. The dead shut their eyes and keep them shut. Chosen in the creator, they blink once to show that they do.
- **The white's colour** is picked beside the page (owner, 2026-12-16: "when you are selecting eye shape you can select the color of the white of the eye"):
  `EyeWhiteControls`, `FaceLook.EyeWhite`. There is no room for its box and the pupil's, so a click on an eye's shape brings up the one and a click on a pupil the
  other, and two tabs over them either (`EyeBoxTabs`). It is the white round every pupil, and under a drawing.
- A cyclops has an eye for a head (docs/SPECIES.md): premade ones do not fit it, and the tiles are greyed. The colour of its iris is picked on the same page
  (owner: "yes give the cyclops the color picker too"), and is the detailed pupil's: the same iris (`Iris`, `EyeBall.Colour`).

### Their pupils

Under the eyes are the pupils: the round one, the detailed one, and a pencil for one's own (greyed on a face with no eyes).

**The detailed one is the cyclops's iris on a small eye**: dark rim, strokes out of a black pupil, a light ring round it. The strokes are the same code
(`SourceArt/CyclopsPerson/iris.py`). The cyclops's glint is made by the shader as it turns; on an eye this small it is drawn on, at the upper left of both, and stays there however the eyes are
turned. It is two thirds as wide as the round white.

**Their colour** is picked in the box beside the page (PUPIL COLOUR: a square, swatches, the hue strip and the code, as the hair's), and is on the eyes as it
is picked. The round pupil is all that colour; of the detailed one it is the iris, its middle stays black. Each keeps its own (`FaceLook.Pupil`,
`FaceLook.Iris`). Picking a hue while the colour is all but black makes it a clear one (`SquarePicker.HueAlwaysShows`): the round pupil begins black, and
black in another hue is black. The creator colours a picture of its own (`EyesInMaking`), or one would be kept for every colour the strip is dragged over.

**The pencil** opens a box there instead with the eye on it, large: brush and eraser, undo, redo, clear, brush size, and a colour picker for the brush.

- **The drawing is on both eyes as it is drawn.** It covers the whole white, so an iris or a whole coloured eye can be drawn as well as a pupil: 128 pixels
  square, see-through where nothing is drawn, with the white of the eye under it. It does not go over the black edge, and grows with the eye.
- **The same way round on both** round eyes, as on the pad, for whoever looks at the face: a letter reads on both. A slanting pair is each other's mirror image,
  and so is the drawing on it. The pad is in the outline of the eye that is worn.
- A press within a few pixels of the middle is in the middle, so one click with a bigger brush is a round pupil in the centre. The biggest brush colours the
  whole round eye with one click. A line follows the mouse from its first pixel.
- **The lids cover it as they cover the round one.** With a picture on it the same eye has its place in the picture at every point (`EyeShape.For`); the detailed one is drawn on it too.
- **Kept and sent** as text in `FaceLook.DrawnPupil` (a packed picture, about 1 KB for a plain drawing; `Pupils.LongestDrawing` is the most that is
  taken, which the busiest drawing there can be fits). It stays on the save while the round pupil is worn, and the pencil brings it back; others are sent it
  only while it is worn (`FaceLook.AsSeen`).

More pupils: a line in `Pupils.All` before the pencil, its picture in `EyePicture.For` and `EyesInMaking.For`, its tile's picture by step 3 below.

More eyes: a line in `Eyes.All` at the end, its outline in `EyeOutline`, and steps 3 and 4 below, with `EyeTests` and `EyeCapture`.

## The nose

**Slits**: two upright slits, pointed at the top, 5 cm tall, 8 mm wide and 4 cm apart, as they are on the owner's first lizard person (measured off the same picture
of its head as the grin: `SourceArt/Mouths/scan.py`), leaning a little apart at the foot. They lie on the head as the eyes do, just under them, in the one dark of
the inside of a mouth; nothing moves them. First put where the model has them, between the eyes and the mouth, clear of every pair of eyes and every mouth as those are
first put (`NoseTests`). Slid 40 degrees down the head and 60 up, and made half as big to twice as big.

**Sliced**: the hole that is left where a nose has been cut off, traced from the owner's picture: sharp at the top, widest two thirds of the way down, 10 cm tall and 6.7 wide, with
the ridge between the nostrils up its middle to a point a third of the way from the top. The hole lies on the head as the slits do, and the ridge is the head's own skin left
bare, so it has whatever paint, scales or metal the head has. As tall as fits between the eyes and the grin as they are first put.

**Human**: 10 cm from the bridge to under the tip, 7 wide over the wings and 5 out at the tip, big and simple enough to read in flat tones. Three balls pulled out of round (the bridge, the
tip and a wing, with its mirror image) run together into one skin, which goes 3 mm into the head all round; the nostrils are dark ovals on it. The game's black line finds its outline by
itself. Unlike every other part it is not drawn over the paint but wears it:

- Its skin is in the head's own material, and each place on it takes the paint of the head straight under it. So a stripe across the face goes on over the nose, and scales, metal
  and finishes come by themselves. It is one of the body's own surfaces (`BodySurface.NoseName`), which is what skin colour and paint are put on.
- The brush knows nothing of it. The mouse is looked for on the nose first, and from there straight down on the head (`CharacterCreator.Nose`), so paint lands where the mouse is seen to be.
- What is closed over the face (the knight's helmet, the claw skull, the squirrel mask, the plastic bag: `HeadWearable.CoversTheNose`) hides it, or it would come through. The 3D
  glasses sit on it: their notch was cut for one.
- Its bridge stops short of the slanting eyes' inner corners, and drinks pour past it (`NoseCapture.RenderTheHumanNoseWithThingsOn`, `DrinkAtTheMouthCapture`).

**Low** is the same nose standing out 35 hundredths as far, two centimetres at the tip (`NoseShape.LowStandsOut`). **Flat** is it drawn: the sides of the bridge running out round the
wings, the underside of the tip and the nostrils, in lines as thick as the edge round an eye, lying on the head over the paint as the slits do.

Another one is a line in `Noses.All`, a shape for it in `NoseShape.Make`, and its picture (`BakeFacesAndRebuild`).

## Adding a mouth

1. A script beside `SourceArt/Mouths/slit.py`: the lip's line shut and open, and what is behind it. `kit.py` makes the skin round it, checks that
   none of it tears or folds, and writes the file. `grin.py` needs the lizard's teeth, which `scan.py`, `trace.py`, `teeth.py` and `split.py`
   take out of the owner's model in that order.
2. A line in `Mouths.All`, at the end.
3. `CityX.UIEditor.HairIconBaker.BakeFacesAndRebuild` (batch): its tile's picture, and the title screen with the tile in it.
4. `MouthTests` then holds it to the sphere, the paint and its picture; look at it with `MouthCapture` (-Graphics).

Tests: `MouthTests`, `MouthPlayTests`, `EyeTests`, `EyePlayTests`, `PupilTests`, `PupilPlayTests`,
`NoseTests`, `NosePlayTests`,
`RedrawRealInputPlayTests.APupilIsDrawnByMouseOnItsPadAndSaved` and `.TheEyesTheMouthAndTheNoseArePutByMouseAndSaved`, `DismembermentPlayTests.Mouth`, `.Eye` and `.Nose`,
`NetworkedPlayerStateSyncPlayTests.HairstyleBeardAndColourShowOnAnotherPlayersCopy`,
`CharacterServiceTests`, `RelayChecksTests`. Pictures: `MouthCapture`, `EyeCapture`, `PupilCapture`, `NoseCapture`.

## Still to do

- Eyes that look about (the owner asked for a blink first). Brows, extras: the FACE tab has their chips and says they are coming.
- A colour picker for the teeth, when the owner asks.
- A moustache sits where a small mouth is and lies across the grin's teeth.
