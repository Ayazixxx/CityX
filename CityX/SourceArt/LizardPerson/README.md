# The lizard person

Owner, 2026-12-15: make the lizard people look like the Meshy crocodile, but with a blank face (ours is drawn on in the creator), the scales
carried on over it, a straight tail with its own bones, and pointed fingertips. "maybe use our playermodel as a base."

**In the game since the same day**, as a species to play (`docs/SPECIES.md`): `game_data.py` writes `LizardBody.bytes`, `LizardPaint.bytes` and
`LizardScales.png` into `Assets/CityX/Character/Resources/Species`.

- **Body and head are our own**: the points, triangles and bone weights of `FusedBody.asset` and `Head.asset`. Only the fingertips are moved.
- **Fingertips**: the finger's own skin drawn out about 4.5 cm into a point, not claws set on top (owner, same day: "make the fingertips in the
  shape of the spikes made out of the extended finger skin").
- **Scales**: 987 are the Meshy figure's own; about 2,300 are grown between them where it was bare or had a face. The chest and belly plates are its own.
- **Tail**: 2.1 m, eight bones `tail_1` to `tail_8` on `hips`, 32 spikes in one row, each stiff on its place.

## Files

- `LizardPerson.blend` (not committed): the model with its full-size textures inside. `LizardPerson.fbx`: the same without textures.
- `Lizard*Colour.png`, `Lizard*Normal.png`: the textures at the size the game would use.
- `build.sh <work folder> <the Meshy fbx>` makes all of it again in about five minutes. `shots.py` takes pictures.
  The source is `Meshy_AI_Crimson_Eyed_Crocodile_Fiend_20261130_generate.fbx` (62 MB, the owner's Downloads, not in the repo).

## In the game

- The body is our own skin with the fingertips moved; only the tail is a mesh of its own. The player paints under the scales, which are a picture
  of bumps and darker seams laid over any colour.
- **The hands have an unwrap of their own**, for the scales alone: on the body's paint all four fingers lie on one strip, so scales drawn there smear.
- The tail swings in the game (`TailSway`); its bones are not animated.
- It has to be made again whenever `FusedBody.asset` changes: the file names our body's points by number (`SpeciesDataTests` fails then).
- `tools/model_qa.py`: over budget in triangles (98,000, of which 85,000 are our own body) and in the full-size textures. Its holes and
  floating bits are the spikes (separate, open underneath, sunk into the tail). Its turned faces are a crease in our own body's wrist.
