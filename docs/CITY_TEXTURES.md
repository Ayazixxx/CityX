# The city's textures

Owner, 2026-12-09: "improve upon the textures of the city make them look cooler look at half life textures keep that early 2000s
game look. keep these current textures saved somewhere incase i want to go back".

The city's sixteen wall and ground materials (concrete, brick, plaster, metal, stone, tile, glazed panel, roof, paving, asphalt,
earth, setts and the sewers' four old bricks) are drawn in code (`View/Buildings/FacadeTextures.cs`) and baked into two pictures,
`Assets/CityX/View/Textures/FacadeAlbedo.png` and `FacadeNormal.png`. A building's own colour is laid over them.

## The two sets

| Set | What it is | Where |
|---|---|---|
| **Gritty** (in the game since 2026-12-09) | the clean materials with Half-Life's kind of wear on them | drawn by `FacadeTextures.Grit.cs` |
| **Classic** (until 2026-12-09) | the clean materials alone | kept as pictures in `CityX/SourceArt/CityTextures/Classic-2026-12-09/` |

**To go back to the classic set** (Unity closed):

```
Unity.exe -batchmode -quit -projectPath CityX -executeMethod CityX.ViewEditor.FacadeTextureBuilder.RestoreClassic
```

or in the editor, the menu **CityX > City Textures > Go back to the classic set**. To have the gritty one again:
`FacadeTextureBuilder.DrawGritty`, or **CityX > City Textures > Draw the gritty set**. Either way only the two pictures change;
nothing else in the game knows which set it is. (Claude can do either in a minute: just ask.)

## What the grit is

What a Half-Life wall has that a clean procedural material has not. (Looked at: the texture sites refuse automated visitors, so
this is from small screenshots of the game's corridors and from what its textures are known for; nothing of Valve's is copied,
every texel here is drawn by our own code.)

- **Painted-in depth**: every joint has a lit edge on one side and a shadowed one on the other, as if a lamp stood up and to the
  left (`Bevel`): concrete pours, metal plates, stone blocks, each brick, each ceramic tile.
- **Water and time**: dirt run down from the top of each pour and each joint (`Drips`), rust weeping from two in five of the
  concrete's tie holes and out of the metal's joints and rivets, damp in blotches, hairline cracks in short lengths.
- **Parts that differ**: one pour, plate, block, brick, flag or roofing sheet a shade off the next; a few blackened bricks, a few
  with the face spalled off, a patch of newer brick; tiles gone yellow, tiles put in later that do not match, tiles gone and the
  bed showing; filth in the grout.
- **Rivets** along the metal's joints; tar swabbed along the roof's seams; oil on the road and the pavement; green in the setts'
  joints.
- **The means of 1998**: a tile is drawn on a grid of 256 texels whatever size it is stored at (`TexelsAcross`: a texel is 8 to
  23 mm, which shows as squares from close by), and each colour channel is stepped down to 40 levels with a dither
  (`PaletteSteps`).
- **Every tile keeps the average colour it had** (`MeanBefore`, measured from the classic atlas), so buildings are the colours
  they were.

The two pictures are also a third of the size they were (2.2 and 2.6 MB against 6.6 and 5.4): big flat texels compress.

## What was tried and taken out

A tile is laid a hundred times over a big wall, so anything a wall shows ONCE is seen as wallpaper. Rendered and removed the same
night: patches of render fallen off the plaster with the brick showing (a grid of red patches up a whole block), cracks left whole
(they close into loops that read as drawings), cracks in the pavement (the same squiggle in every fourth flag), a trench cut along
the road. What is left is wear that reads as texture: many small streaks and stains, none with a shape of its own.

## The streets keep the classic look (2026-12-11)

Owner: "return the street textures to the previous version before i had fable improve the textures. just the streets". The pavement, the
road and the setts (`FacadeTextures.KeepsTheCleanLook`: slices 8, 9 and 11) are drawn clean and at full resolution again, with no wear and no short
palette; every wall, the roofs and the bare earth keep the grit. `FacadeLookTests.TheStreetsAndTheMetalAreDrawnAsTheyWereBeforeTheGrit` holds the
three street tiles in both atlases to the kept classic pictures, texel for texel. Going back to the whole classic set is unchanged.

## The lifts keep the classic metal (2026-12-14)

Owner: "restore the inner elevator textures back to how they were before the latest new textures revamp". The cabins and the lifts' doors have a
material of their own (`LiftMetal`, `FacadeTextureBuilder.EnsureLiftMaterial`, `CityStreamer.LiftMaterial`): the facade shader with a texture
array of one tile, the metal drawn clean (`FacadeTextures.BuildClean`). `FacadeLookTests.TheLiftsMetalIsAsItWasBeforeTheGrit` holds it to the
kept classic pictures, texel for texel. The shaft's own concrete is the buildings'.

## The metal is clean again everywhere (2026-12-15)

Owner, at a picture of a metal-clad wall streaked with rust: "get rid of whatever this rusted metal texture is return it back to its state before
the big texture revamp". Slice 3 joins the streets in `KeepsTheCleanLook`: no rust, no rivets, no short palette. The same tile is on metal-clad walls,
steel footbridges, roof plant, ducts, railings, shutters and metal furniture, so all of those lost their rust too.

## Not done

- **A second and third tile of each material**, picked by where the wall is: that is how Half-Life got away with a big stain or
  a sign on a wall, and it would let the one-off details back in. It needs the shader to choose a tile; not started.
- The buildings' insides, the props and the characters are other textures; only the city's sixteen were redrawn.
- Looked at from the spawn in the classic test city, by day; not at night, not in rain, not in the game's own bigger city.

## Tests and pictures

`FacadeLookTests` (every tile wraps without a seam, keeps its slice's colour, is drawn in big texels of a short palette),
`SidewalkPavingTests` (the paving's joints are where the flags are). `CityTextureCapture` (Explicit, `-Graphics`, names its
pictures with the environment variable `CITYX_SHOT_TAG`) writes `Logs/CityShots/city-textures-*.png`: a street, the nearest
walls from 4 and 16 m, the ground underfoot, the roofs. `FacadeSwatchCapture` renders the sixteen as swatches.
