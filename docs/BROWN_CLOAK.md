# The brown cloak (2026-12-17)

Item `hooded_cloak`, "Hooded Cloak", a top. Made new; the first one (a Meshy figure, cut and bent to the body for the Godot game) is gone.

Owner, 2026-12-17: "redo the brown cloak we have its a super outdated model and was made for the godot version, remake it in t pose position so the
arms bend cleanly without stretching"; with a red line drawn round the hood's opening, "trim the extra fabric that is leftover material from the
round face"; "also make it wrap around cleanly toward the bottom, there are some missing bits or "rips" in the cloak toward the bottom"; "once you
have remade the cloak make sure its functional for player animations without body clipping through"; and, "dont try to remake the model try to remake
the concept using the model as a reference".

## The cloth

`SourceArt/BrownCloak/brown_cloak_build.py` makes it from nothing, headless (`blender --background --factory-startup --python brown_cloak_build.py --
<folder> [--render <folder>]`): one sheet of quads in rings, about 8,000 triangles, plain brown, no picture on it.

- The robe is a tube from the ankles to the collar, 56 points round, with eight soft folds in the skirt. It is closed all the way: the hem, the two
  cuffs and the face are the only open edges (`HoodedCloakMeshTests` counts them), each turned in so the cloth shows a thickness.
- The sleeves are made **straight out**, wide at the cuff, and the cloth is weighted there. Put to the arms-down pose the game binds clothes in, it
  folds away under the arm; with the arm up it is as it was cut, so nothing stretches at the armpit.
- **It lies on the body** (owner, later the same day: "it appears as if the shoulders on the brown cloak are raised as if he is shrugging ... make it wrap
  around the shoulder cleanly", "just make the whole thing fit to the body as a cloak should be"; the hoodie and the coats were the guide). The first cut
  stood 9 cm over the shoulders and went up to the neck at its full width. Now the shoulders slope down from the hood, the chest is 3 to 4 cm off the
  skin and the skirt widens from the waist. Its last step (`lay_on`) evens the hanging cloth over the shoulders and chest and keeps it 2 cm off the
  player's own skin (`FusedBody.asset`), so the crease before the arm is cloth too.
- The cuffs end at the stem of the thumb, where the hoodie's do (owner: "make the cuff of the sleeves rest at the same point as the hoodie"), and are
  wider in front there, so the thumb is inside.
- The hood lies close on the head, with a soft point on top, and the face fills its opening, as in the owner's own drawing. The first one stood off the
  head ("it looks bad way too big hovering over the head"); `HoodedCloakMeshTests` holds it within 11 cm. From level with the middle of the head the
  cloth falls to the shoulders, and its lower edge lies over the seam there; in front that edge is sunk in the robe, or it stood off it in dark slits.
- Its lower edge moves as the robe under it does, then it goes over to the "collar" helper bone (which goes where the head goes) and slowly to the
  head itself: over a short way the cloth crumpled at the nape as the head tipped.
- Hair is hidden while it is worn, as under a hat (`HoodedCloak`, `CharacterHair.Cover`), on other players' copies too: a hood this close has no room
  for it.

`HoodedCloakBuilder` (menu: CityX > Rebuild Hooded Cloak) bakes it, with the body's torso and upper arms not drawn under it, but for the neck seen in
the hood's opening. The legs are drawn: a hem blown up shows them.

## The skirt

A coat's skirt hangs on four bones that swing with the thighs. On a robe closed all the way round, a knee raised to climb tore them apart. So a robe
hangs on points of its own: 12 strands round, 5 points each, a bone on every point (`robe0` to `robe59` under the hips, made when it is put on).

- `RobeSkirt` (pure, tested alone): each strand is laid from the waist down, as near to how it hangs as the legs let it, so it goes over a raised
  knee and falls from there. Then the strands hold each other to the cloth's width, three rounds, and whatever is in a leg is put on the side of it it
  belongs on. The hem follows a moment behind, and blows back a little with speed. Turned over in a flip it goes with the body.
- On the floor it bunches up, facing outwards. Lain flat the folds stood on edge and their lower halves went through the ground.
- Cloth on the wrong side of a leg counts as gone through it only near it (`StillBehind`). Before, the front of the hem under a knee raised higher than
  the hip was thrown back over the thigh, and crept into it.
- `RobeCloth` gives it the legs as thick as the widest trousers and boots, and the seat.
- `GarmentHelperBones` sets it every frame after the pose is final. It needs only the pose, so it is the same on another player's copy without anything
  sent. In a crowd: in full near the camera; far off the strands hang each on its own; off the screen, nothing.

Another robe needs `robe_bones` in its `write_garment` (SourceArt/garment_rig.py) and points in `RobeSkirt.Columns` a ring; the rest follows.

**Cost** (in the editor): 0.31 to 0.35 ms a robe near the camera, the same as a long coat's skirt; 0.10 ms far off. Nothing for the garbage collector.

## What was looked at

`HoodedCloakCapture` (Explicit, `-Graphics`, one at a time): standing, walking, sprinting, backwards, sideways, crouched, jumping, climbing, on the
grapple's rope, knocked down, and fighting with fists, sword, bo staff, sledgehammer and shotgun. Each moment twice, the second with the skin painted
magenta and the trousers green: they show at the hands, the throat and under the hem only. `HoodedCloakPlayTests` holds the legs to it on the move and
climbing. Every species, and the jetpack over it, in `SpeciesCapture` and `JetpackCapture`.

A foot thrown out behind in a run or a jump comes out from under the hem, as it would. The lizard's tail goes through the back, as through any top.
