# A human's skin

Owner, 2026-12-17, looking at the cyclops: "i feel like the human should have some slight ab and chest lines/imprints like the cyclops body does. not
at detailed as the cyclops with all the flesh and innards lines but just slightly more detailed and human resembling." Then, on the pictures: "those
kinda read as boobs make it obviously masculine", "maybe raise the chest a tiny bit higher", the collarbones where they drew two red lines, pictures of
cartoon bellies (each block apart, a shadow under it), and "adjust the pelvis area and legs and everything as needed ... a little better and more
humanlike while maintaining our cartoony artstyle and proportions", "just dont totally change the whole thing so none of the clothes fit".

- **A picture, not a shape.** No point of the body moves: every garment, cut and mask is as it was. `HumanSkin.png` is what the body's shader lays
  under the paint (`CityXScales.hlsl`, the cyclops's flesh and the lizard's scales go the same way): blue takes a share of the paint's light along a
  line, so it is a darker shade of whatever colour the skin is; red and green tilt the light over the dips and ledges; alpha is 1 (dry).
- **The lines** are a table, `lines.py`: each a name, the places it runs through (`../SpeciesTools/places.py`, as the cyclops's muscles are written),
  how dark, how deep, how wide, how its ends thin away, and for the chest and the belly's blocks a ledge above and a soft shadow beside it.
  The chest is two flat plates whose lower edge is level and turns up into the armpit: curved, it read as breasts.
- **Who has it:** every body shown as a human through `SpeciesBody.Wear` (the player, other players' copies, the title's figures, the creator).
  The city's own people (hobos, civilians) are not: their skins are their builders' materials.
- **Coarse places.** On top of the shoulders a texel of the paint is centimetres across: a dip there comes out as speckles, so the collarbone is a
  line only, and `skin.py` lets no slope through where the paint is that coarse. A row of the trunk is 8 mm tall: nothing level can be finer.

`sh build.sh <work folder>` makes it again in under a minute. `HumanSkinCapture` (-Graphics) renders it before and after; `HumanSkinTests` holds
what the picture may do (only darken, dry, nothing on the head).
