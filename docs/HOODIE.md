# The hoodie (2026-11-30)

Owner, 2026-11-30, with two Meshy models of a ball-headed figure in a hoodie (one in a T-pose, one with its arms down): "make a basic hoodie
item using this model that we can put images on using the heat press and make a bunch of color variations easily. there is a t pose version
and a arms down version attached. use whatever you think would make the process easiest. do the best just you can separating the playermodel
from the hoodie"; then "and lower the face count to a reasonable amount".

## How it plays

- `/spawn hoodie` (the grey one), `greyhoodie`, `blackhoodie`, `whitehoodie`, `brownhoodie` (owner, 2026-12-01: "make a brown variation of the hoodie and throw it in the hobo clothes rotation"), or `/equip ...`. Worn as a top, like the T-Shirt (not over one:
  coats go over shirts, the hoodie does not). Common.
- At the heat press it is offered with the T-shirts: a design prints on its front and its back where the press screen shows it
  (docs/HEAT_PRESS.md). The hood lies over the top of a back print, as on a real one.
- On the ground it lies flat on its back, front up, print and all (`HoodieFlatMesh`).
- Another player's copy wears the same colour and the same print (the item list every body draws from, `NetworkedPlayerWiring`).

## A new colour

One line in `Items/HoodieColourways.All` (an id, a name, a console name, a colour), then CityX > Rebuild Hoodies (or the scene rebuild) and the
title screen rebuild. The item, its prefab, its material, the console's name for it and the item lists all follow from that line. Every colour
is the same hoodie with the same grey detail texture tinted its colour; an id is what a save stores, so never change one once shipped.

## The model

`SourceArt/Hoodie/hoodie_build.py` (Blender, headless) makes `Wearables/Models/Hoodie.json` and `Wearables/Hoodies/HoodieDetail.png` from
Meshy's arms-down model (the game's body is modelled and bound with its arms down; the T-pose one was not needed):

- **Separating the figure from the hoodie.** Meshy's model is one grey surface with no paint, so it is cut by shape: the head is a ball sitting
  on the collar, the hands come out of the cuffs, the legs out from under the waistband. Each is grown over the surface from its far end
  (the head's top, the fingertips, the feet) until it meets the cloth's edge; the cuff's and waistband's end faces, which look down the arm
  or down, stop it and stay the hoodie's lip. Four openings are left (neck, waist, two cuffs) and nothing else.
- **On the game's body.** Scaled to 2.6 m, moved 3.6 cm back (the figure stood forward of the body). Each sleeve is laid along the game's arm
  ring by ring (Meshy's hung a little forward) and **shortened by 5 cm** to end at the wrist, as the parka's does: Meshy's ran halfway down the
  game's bigger hand, and a bent wrist would have gone through it. The sleeves are pushed straight out from the arm's line to clear the arm
  and hand by 1.2 cm (the cuff opening takes the hand's outline), the rest of the cloth out the way the skin under it faces.
- **Reduced to 8,000 triangles** from Meshy's 591,512, then the pocket's edges drawn in: **8,587** in the game (a top: fine up to 10,000).
  `tools/model_qa.py --kind top`: PASS (no holes, spikes, z-fighting, loose bits; four openings).
- **The owner's trim** (2026-11-30: "i trimmed the fat around the vneck how i wanted"): they took 45 faces of the collar's lining out inside
  the V-neck, in Blender, on the reduced hoodie (`CityX/SourceArt/Hoodie/hoodie_trim.blend`, not kept in git). That cut is
  `SourceArt/Hoodie/HoodieTrim.glb`, and the build takes it in place of its own reduced hoodie (`--trim`), matched face by face: nothing else
  of it was moved. To trim again: open the trim file, cut, export the hoodie over `HoodieTrim.glb` (or save and say so), and run the build.
- **The pocket** (owner, 2026-11-30: "the front pocket design is too bulky and ugly can you copy the front pocket design from this other
  hoodie model i generated. its a much better design and is less bulky", "make it look clean"; `SourceArt/Hoodie/hoodie_pocket.py`).
  Meshy's own stood 6 cm off the front and bulged round the hips. The front there (0.905 to 1.33 m up, round to 84 degrees either side) is
  made again: the cloth is read round the trunk as a cylinder, and the hole filled with the smoothest sheet that meets the cloth round it,
  slope and all. On it, the pocket of the owner's "Hooded Void" Meshy model, measured on it scaled to 2.6 m against a 5 cm grid: 34 cm tall
  on the waistband, its top edge straight and 34 cm wide, its sides curving out to 51 cm at the bottom, the openings along each side from
  29% of its height up to the top corners. It stands 1.2 cm proud (a little more over its middle), sewn round with a 6 mm soft edge; along
  each opening a rolled lip with a slit behind it. Its edge and slits are creases drawn in as lines of points, so the game's outline draws
  them as clean single lines however coarse the rest of the cloth is.
- **The texture's layout, for prints.** The front is laid out as seen straight from the front, the back (the hood's outside with it) as seen
  from behind, at one scale, in the T-Shirt's front and back pieces (`ShirtPrintLayout.FrontPiece`, `BackPiece`): so a design lands where the
  press screen showed it, and the printing code is the T-Shirt's. The sleeves are unrolled round the arm below; the rest (the hood's inside,
  the lips, the sides) is packed in a corner. Faces turned more than about 60 degrees from the front or back are not printed on: a print stops
  at the sides (wrapped round under the arms it was stretched).
- **The detail texture**: the shading in the creases (folds, the pocket, the hood, the armpits) baked onto the game's hoodie, grey and mostly
  white, so each colour stays its colour. It is baked off the game's hoodie itself made finer and, away from the new front, laid back onto
  the full-detail cloth's folds: one sheet, so no seam between the old cloth and the new shows in the shading (baked off two pieces, it did,
  as scratches).
- **Skinning** (`garment_rig.py`, the parka's steps): the trunk's own cloth does not follow the arms below the chest, the armpits share the
  half-turning shoulder bones, the collar and the hood's rim ride the collar bone.

## In the game

| Piece | What |
|---|---|
| `Items/HoodieColourways`, `Items/ItemColourway` | the colours; one colour of a wearable (the cape's and the gloves' use it too) |
| `Wearables/Garments/Hoodie` | the worn hoodie: a `PrintableTop` |
| `Wearables/Printing/PrintableTop` | a top a design can be pressed on (the T-Shirts and the Hoodies): its print fit, its design shown worn and on the ground |
| `Wearables/Editor/HoodieBuilder` | the mesh, the flat ground mesh, one prefab and material a colour, the print fit, the body hidden under it |

The body under it is not drawn but for what it leaves bare: the hands past the cuffs (and 4 cm up inside them), the neck inside the collar,
and the hips' skin up to 4 cm over the waistband (hidden where covered, its cut edge showed under the waistband as light teeth).

## Tests and pictures

- `HoodieTests` (EditMode): every colour its own top in its colour, in the bodies' item list; the budget, four openings, the cuffs at the
  wrists; the detail light grey; lying flat front up; the body hidden but at the hands, the neck and the legs. `ShirtDesignTests` checks the
  print fit of the grey and black hoodies with the T-shirts'.
- `HoodiePlayTests`: a worn hoodie offered at the press and back printed; another player's copy wears its colour and print.
- `HoodieCapture` (Explicit, -Graphics): every colour from four sides, printed, the collar and a cuff close, walking, sprinting, arms out,
  lying, and the press screen's pictures. `Logs/CityShots/hoodie-*.png`.

## Not done

- Hood up (`/hoodon`, as the coats have it): Meshy's model has the hood down only.
- With the arms lifted high, the cloth between the sleeve and the side stretches into a fold under the arm (the sleeves are not cut loose
  from the body as the T-Shirt's and the parka's are).

## Over jeans (2026-12-01)

Owner: "fix the belt loops from the jeans clipping through the hoodie". The jeans' waistband was drawn in for a T-shirt's hem when they were
fitted (docs/BLACK_JEANS.md), but the hoodie hangs closer round the hips, and the belt loops, 4 cm off the band, came out through it above its
hem, most of all from below. Now trousers worn under any top (not under a coat, which has its own rule) are tucked inside it
(`Wearables/Garments/UnderTop`, used by `SkinnedGarmentCombiner`): the top's cloth is read round the trunk as a cylinder, an angle and a height a
cell, and wherever it lies round the trousers they are kept 3.5 cm inside its innermost layer (room for the two to move apart in a sprint;
1 cm left a loop showing mid-stride). Below its hem, and where it is not, the trousers are as they were. Made once for a pair and a top.
`UnderTopTests`; `HoodieWaistCapture` (`hoodiewaist-*.png`: from below as the camera looks up, the side, behind, in a sprint).
