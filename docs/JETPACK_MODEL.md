# The jetpack's model and straps (2026-11-30)

Owner, 2026-11-30, with Meshy's "Twin Rocket Pack" and a picture of a figure wearing it: "i want to change the jetpack model we have to the mesh file
attached. make it have brown straps that fit over the playermodel like the image attached. i also want them to fit over all the clothing tops and
not clip into them so im not sure if the strap length should look differen based on the top you are wearing or if thats worth doing you let me
know. but i want the side with the metal "gate" to be facing backwards not pressing up against his back"; then "also lower the meshy model to a
reasonable face count".

How it flies is unchanged (docs/FLIGHT.md).

## The model

`SourceArt/Jetpack/jetpack_build.py` (Blender, headless) makes `Weapons/Jetpack/Jetpack.glb` from Meshy's zip:

- 1,517,662 triangles down to 4,500 (a prop's budget is 5,000, `tools/model_qa.py`).
- No texture: each face takes the colour Meshy's texture shows under it, and the model is split into three parts of one colour each, drawn in the
  game's cel look: Shell (silver tanks and bracket), Cones (red nose cones), Rings (the dark rings and nozzles).
- 0.85 m tall as made, shown 1.1 times bigger (0.94 m; owner, 2026-11-30: "make the jetpack 1.1x bigger ... dont scale them up just make them
  longer or shorter": `JetpackBuilder.PackScale`, the front kept on the back, the straps made to the tanks where they now are, their width as it
  was): the cones beside the head, the nozzles at the small of the back, as in the owner's picture.
- Meshy's own way round puts the bracket between the tanks, with its gate, at the back, away from the wearer (`JetpackStrapsPlayTests` checks it).

`JetpackBuilder` makes the prefab: the three parts under a `Pack` child, a flame under each nozzle (`Jetpack.FlameEffect` and `TwinFlame`, burning
together), the engine and wind loops, and the straps. `Jetpack.BackPosition` hangs it on the Spine bone with its front on the back.

## The straps: one shape for every top, fitted when worn

Answer to "should the strap length look different based on the top": yes, and it is done for every top by itself, not by hand per top. The straps
are not a model; they are made on the body when the jetpack goes on, and made again whenever the clothes change (`Wearables/Straps/BackStraps`,
the shape in `BackStrapShape`, pure):

- Each strap is a loop as a backpack's is: out of the top of its tank, over the top of the shoulder, down the chest, round under the arm along the
  ribs and back into the tank's lower side (`BackStrapShape.OnBody`, the right strap; the left is its mirror). 7.5 cm wide, 1.2 cm thick, brown.
- Laid on the bare body as the cape's yoke is, then lifted over what is worn, a T-shirt or a padded parka alike, with 1.4 cm to spare (it moves a
  little against the cloth as the body moves). The cloth's surface is measured, not only its points (a coat's faces are large at the shoulder), and
  each edge of the strap rises on its own where the cloth under it rises (the strap tips to lie on a slope instead of cutting into it). It rises
  and falls no steeper than 0.6.
- Where it lies on cloth it moves as that cloth does (its weights are the cloth's, averaged across its width); elsewhere as the skin under it.
- The pack itself is pushed back off a thick coat or a hood on the back, so nothing is in it.
- What is NOT under the strap, by design, as on a real one: a collar or a hood (cloth moving with the neck or the head, or on a garment's own
  helper bones: the Midnight Coat's fur collar lies right on the shoulders and stands some 20 cm up beside the head; lifted over it, the strap stood
  up beside the head), cloth hanging more than 10 cm off the body (the hooded cloak's drape, an open coat's front), and a sleeve below the chest
  (the strap runs between the arm and the ribs). These lie over the strap.
- On another player's copy the straps are made the same way from that body and its clothes: nothing more is sent than that the jetpack is worn.

## Tests and pictures

- `BackStrapShapeTests` (EditMode): the loop's shape on the bare body, just off the skin; over every skinned garment the game has, no cloth over
  the strap within 3 cm; the pack pushed back only by what is in it.
- `JetpackStrapsPlayTests`: on the real body, the straps over the shoulders and down the chest, the gate behind; every top in the game worn
  under it, nothing coming out through the straps; another player's copy wears them.
- `JetpackCapture` (Explicit, -Graphics): bare and over a T-shirt, a parka, the Midnight Coat and the hooded cloak, from behind, the front, the
  side, three-quarters and close on the shoulders; walking and sprinting; lying. `Logs/CityShots/jetpack-*.png`.
