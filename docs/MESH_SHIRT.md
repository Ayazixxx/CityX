# The Mesh Shirt (2026-12-07)

Owner, 2026-12-07, with three pictures of a short-sleeved netting shirt (a dark diamond grid over bare skin, a solid collar and solid
cuffs): "I want you to make these like mesh armor/fishnet shirts ... dont make them green ... make the transparent part transparent in
game with the grid lines not transparent and the collar and cuffs non transparent as well."

`/equip mesh` (also `meshshirt`, `fishnet`, `mesh_shirt`) or `/spawn mesh`. Item `mesh_shirt`, shown as "Mesh Shirt" (my working name: the
owner names things), a top, Common, in every item list.

## What it is

- **The T-Shirt's own cut** (`TShirtMesh.asset`, docs/TSHIRT.md): same fit, same sleeves, same folded model on the ground. Nothing new was
  modelled.
- **Netting painted on its texture** (`ShirtNetting`, `MeshShirt.png`, 2048 square): near-black threads 6 mm wide, 4.5 cm apart each way
  along the texture's two diagonals (about 5 mm and 3.5 cm on a real person: this body is 2.6 m), so they make diamonds, one size all over
  the shirt. Between the threads the texture is see-through.
- **Between the threads, a sheer dark cloth, 25% see-through** (owner, same day: "make the mesh shirt 75% solid 25% see throgu"; of the first version: "make it less transparent it is
  completely clear make it like 70%"): a second layer of the same shirt drawn over the first (`MeshShirt.Sheer`, `MeshShirtSheer.mat`,
  `SkinnedGarment.OverlayMaterial`), the bands' dark grey blended over the body at 75%. Two layers because one material cannot both cut
  the threads out solid (so they are lit, shadowed and outlined) and blend the cloth between them. Where two layers of the shirt lie
  over each other (a sleeve against the flank) the tint is twice as dark, as two layers of sheer cloth are.
- **Solid dark grey bands** along every opening: the collar (3.5 cm from the neck's rim, the T-Shirt's own crew neck band), each cuff and
  **the hem** (2.5 cm). The hem's band is mine: the owner named the collar and cuffs; without one the netting just stops in mid-air round
  the hips. One line to take out (`ShirtNetting.Rims`).
- **Cut out, not blended** (`BlenderGarmentMesh.CutoutMaterial`): a texel is cloth or it is nothing, so the shirt is lit, shadowed and
  outlined like any cloth and never sorts wrongly against hair, glass or smoke. The texture's smaller copies keep as much thread as the
  full one (`mipMapsPreserveCoverage`), so the netting does not fade out with distance; far off it reads as a grey shirt.
- **Its outer face only.** With both faces drawn, the far side's threads showed through the near side's wherever the shirt hangs off the
  body: a dark tangle down each flank.
- **The body is drawn under it** (it hides none of it, unlike every other top), so skin, body paint and tattoos show between the threads.
- **Folded on the ground it is solid cloth** (`MeshShirtFolded.mat`: the same texture, not cut out, dark grey between the threads): folded,
  the netting's layers and the folded model's inside made a tangle of lines.
- **Nothing is pressed on it at the heat press** (`MeshShirt` is not a `PrintableTop`): there is no cloth to print on, and a pressed
  design's texture has no see-through part.
- **Other players** see it worn like all clothing.

## The numbers to tune

| Number | Now | Where |
|---|---|---|
| Threads apart / wide | 4.5 cm / 6 mm | `MeshShirtBuilder.CellMetres`, `ThreadMetres` |
| Thread colour | near black (24, 24, 27) | `MeshShirtBuilder.Thread` |
| Band colour | dark grey (58, 58, 66) | `MeshShirtBuilder.Band` |
| Collar band / cuff and hem bands | 3.5 cm / 2.5 cm | `MeshShirtBuilder.CollarReach`, `HemReach` |
| The cloth between the threads | 75% solid (25% see-through) | `MeshShirtBuilder.SheerOpacity` |

Another colour is another texture and item with the same mesh, as the T-Shirts are.

## Tests and pictures

- `MeshShirtTests` (EditMode): its item; the T-Shirt's mesh, see-through material, nothing of the body hidden, not printable, the sheer
  cloth 25% see-through and blended, solid when folded; a thread is solid and the middle of a diamond clear; on the real mesh every opening has its solid band and the rest is mostly
  see-through.
- `MeshShirtCapture` (Explicit, `-Graphics`): `Logs/CityShots/meshshirt-*.png`, standing, at the game camera's distance, far off, in a
  sprint, and folded.

## Not done

- **No armour.** The owner called it mesh armour; whether it protects, and how much, is theirs to say (`ArmourRatings`).
- **Long sleeves, other colours**: the same painter on the Long Sleeve T-Shirt's mesh, or with other colours.
- **Skin through the cloth in extreme poses**: the body is no longer hidden under this top, so where the T-Shirt's cloth dips into the
  body (a deep arm swing) the threads vanish there for a moment. Not seen in the standing and sprint pictures.
