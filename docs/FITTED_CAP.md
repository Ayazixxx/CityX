# The fitted cap (2026-11-24)

Owner, 2026-11-24, with a picture of a fitted cap seen from below, its crown circled in red and its brim outlined: "make a basic fitted cap
model we can make a bunch of colorways for use this links as guide to help you build it but make it fitted to our playermodel's round head like
the red circle image i attached" (the guide: a set of fitted baseball caps on Sketchfab).

Item per colourway (`Items/FittedCapColourways`): the first is `black_fitted_cap`, "Black Fitted Cap", on the head (the helmet slot), Common.
`/spawn cap` (the first), `/spawn blackcap`.

## The model

Made in code (`Wearables/Editor/FittedCapBuilder`), about the head's centre (the Head bone's pivot), 2,248 triangles:

- **A round crown**: the head is a ball, and seen from above the crown is a circle, as the owner drew it. Six panels hug the head 1.2 cm off
  it, each puffed out 7 mm at its middle so the outline draws the seams between them. The band sits above the eyes in front (10 cm above
  the head's centre) and low behind (5 cm below it), as a cap is worn.
- **The brim** out in front, as wide as the crown where it meets it: its sides run straight forward and come round at the front (27 cm out
  at the middle), sloping down a little and its sides a little more, as far down as it reaches out (so it does not hang at the sides). 9 mm
  thick, its underside in its own colour.
- **A button** on top.
- The hair is hidden under it, as under the Farmer Hat (every style but the shortest came through a crown that hugs the head).

All the measures are named at the top of the builder.

## A new colourway

One line in `FittedCapColourways.All`: an id, a name, a console word, and three colours (the crown and the brim's top, the brim's underside,
the button). Then rebuild the scene and the title (the builder, the item list, the console and every body's item prefabs read the list).

## Tests

`FittedCapTests` (every colourway an item on the head with its prefab and its three colours; the crown round from above and just off the
head everywhere; the band above the eyes and lower behind; the brim out in front). Pictures: `FittedCapCapture` (`fittedcap-*.png`: front,
three-quarters, side, from above behind, straight down, close, and with every hairstyle).

## Trimming the hair under it by hand (2026-12-01)

Owner: "I want to trim the hair poking through the cap hat can you set something up in blender where its in the position it is in ingame so i can to the trim
manually ... do each of the hairstyles the hobos have". `CityX/Export Hobo Hair Under The Cap` (`UIEditor.HairUnderCapExport`) writes the head, the cap and every
hobo's hairstyle (kick, dreads, bob cut, hyde, spikex, IDK), each placed by its fit in force, as OBJs in the head bone's frame to `SourceArt/HairUnderCap/`.
`HairUnderCap.blend` (not committed) holds them as a scene "HairUnderCap", one collection per style side by side, each with its own head and cap, imported with
forward -Z, up Y. The trims come back into the game as the styles' under-the-cap versions (not built yet: the hair is hidden under the cap until then).
Test: `HairUnderCapExportTests` (the export covers every hobo's style).

The bob cut cut by script (owner, same night: "why dont you try getting rid of the all the hair poking through with hair1 ... just above where there bottom of
the hat wraps around the head and delete everything above"): `SourceArt/HairUnderCap/cut_under_cap.py` cuts a style in `HairUnderCap.blend` along the cap's
band (very nearly a tilted plane: 10 cm over the head's centre in front, 5 cm under it behind), 1 cm above it, and throws the top away; the uncut hair stays
hidden beside it (`<style>_hair_original`), and running it again cuts afresh from that. The bob cut: 1,840 faces to 927.

Then (owner, of the level cut: "around the sideburn you cans see a line where you cut everything in front ... make it like the old crop where the sideburn
stays whole everything in front visible just not underneath the hat"): mode `covered` takes away only what the crown covers. A corner is covered when the
line out from the head's centre through it crosses the crown's cloth (the brim left out), so under it or poking out through it; a face goes when any of its
corners is covered (with all, faces reaching from under the brim up into the crown poked out above it). The bob cut: 1,840 faces to 1,302, the sideburns and
the hair under the brim whole, nothing through the cap.
