# Hairstyles: choosing one, colouring it, placing it, adding one

## What there is now

- **Styles** (`CharacterHair.ValidStyles`): `none`, `hair1` (the bob cut) and
  `danny` (added 2026-09-27 from a user-supplied `Danny.glb` -- SEE ITS OWN
  WARNING BELOW: the model does not actually look like hair). The
  earlier `embermane` and `animehair0` were removed as outdated (2026-09-26),
  models and all. A character saved wearing either still carries the name;
  `SetStyle` ignores a name that is not in the list, so they load **bald** until
  they pick again. A save file stores the string, so a style's name never
  changes once shipped.
- **The selector**: the creator's HAIR tab shows one picture per style, a plain
  white head wearing it, built from `ValidStyles` (`HairPage`), so a new style
  gets its tile with no builder edit. Four to a row; past four rows the grid
  scrolls. The worn style's tile is framed in gold (`HairStyleTiles`). The
  pictures are baked into `UI/Resources/HairIcons/` by CityX/Bake Hair Icons
  (`HairIconBaker`): a NEW STYLE NEEDS A REBAKE, and until then its tile shows its
  short label. The same list is wired onto the character list's figures on the belt,
  the player in the world and the in-game redraw creator
  (`HairAssets.StyleMeshes`, which walks `ValidStyles`, so the lists cannot drift
  out of order).
- **The colour**: any colour. Under the styles on the HAIR tab: a
  saturation/value square, 12 hair-coloured swatches, a hue strip and a preview
  (`HairPage`, `HairColourControls`). It only appears while the character has
  hair. The colour is kept while bald and worn by whichever style comes next.
- **The automatic fit**: `CharacterHair.FitToHead` scales the mesh so it is
  `WidthOverHead` (1.12x) the head's width, stands its top `CrownLift` above the
  crown and centres it on the head. It only needs the mesh's bounds.

## How a colour is kept and shown

- `CharacterSave.HairColour` holds it (default `DefaultHairColour`, the golden
  blond every head wore before). A save from before hair had a colour has no
  such field and loads as the default; a see-through colour is repaired to the
  default, black is a perfectly good colour and is left alone.
- `CharacterHair.SetColour` dyes the worn mesh **through a MaterialPropertyBlock
  per renderer**, so the one shared `Hair.mat` is never touched and every head
  has its own colour. (The cost is that those few renderers do not batch, which
  is nothing for a head.)
- It is applied everywhere hair is shown: the creator, the character list's
  figures on the belt, the world player (`CharacterIdentity.Apply`), the ReDraw
  creator (which opens on the character's own colour and saves a new one back)
  and other players over the network (`NetworkedPlayerIdentity` sends it with
  the style).

## Placing a style by hand (no console)

1. Press **Play** (any scene with a head: the title's creator, or the world).
2. In the Hierarchy select the character (the creator's body, or the player)
   and look at its **Character Hair** component.
3. Pick the style in the **Style** drop-down there if it is not already worn.
4. Press **Select the hair**. The worn hair (an object called `Hair` under the
   head bone) is selected and the Scene view frames it.
5. Drag it with the Move / Rotate / Scale tools, or type numbers into its
   Transform. Every change is live on the head.
6. Press **Save this placement**. The numbers are written into
   `Assets/CityX/Character/Resources/HairFits.asset`, which survives leaving Play
   Mode and is read by every head wearing the style: creator, character list,
   player, redraw creator.

**Go back to the automatic fit** deletes the saved entry. The **Now** line in the
Inspector shows the current numbers if you want to paste them somewhere.

Nothing is applied until Save: while dragging you are moving one head's hair,
not the shared fit.

## What the Hair1 model is

`Hair1.glb` is a full **bob cut**: one mesh of about 800 vertices, no UVs, one
plain material, a node that scales it 1.41x and lifts it 1.3 m. That node
transform is **baked into the vertices once** (`HairAssets.Hair1` writes
`Hair1Mesh.asset`): a glTF with one node imports as that node itself, so a fit
measured on the raw vertices lands the hair the wrong size and floating. Delete
`Hair1Mesh.asset` to re-bake from a changed model.

It covers the whole head: a straight fringe across the forehead, the sides down
past the ears, and the back to the nape. It faces +Z (fringe to the front), so its
yaw is 0, and the automatic fit sits it well without hand tuning.

## Danny: working now, in every scene

`Danny.glb` (2026-09-27) imports and bakes cleanly -- same single-mesh-under-one-node
shape as Hair1, no textures, one material -- and is fully wired (`CharacterHair.Danny`,
label "DAN", its own button, `HairAssets.Danny()`). The file itself was never
re-exported (still the original commit's mesh -- confirmed via `git log`), but the
user's own hand-placed fit (dragged live in the creator, saved through the Inspector's
"Save this placement" button) turned it into a real, full-coverage hairstyle -- see
`Logs/CityShots/hair-danny-front/side/back.png` for the current look. The earlier
"a couple of gold spikes, bald scalp" report was the AUTOMATIC fit on this mesh, not
the mesh itself; a hand-tuned fit fixed it completely, no re-export needed after all.

**A second, separate bug then made it invisible in the actual game only:** the world
player's `CharacterHair` (added at scene-build time by `CityMassingSceneBuilder`, not
baked into `Player.prefab` -- see its own `HairAssets.AddTo` call) had its
`StyleMeshes` array frozen from BEFORE Danny existed (`CityMassing.unity` was last
rebuilt for the bullet-hole/knock-shatter fix, a commit after Danny's own wire-up
commit that only rebuilt the Title scene). One entry (`Hair1Mesh`) instead of two, so
`MeshFor("danny")`'s index landed past the end of the array and `CharacterHair.cs:357`
silently returned null -- no error, just nothing drawn. Looked perfect in the creator
(which `TitleScreenCapture` rebuilds fresh every time), invisible in the real game.

Fixed by rebuilding the scene (`CityX/Rebuild Massing Scene` menu item, or
`CityX.ViewEditor.CityMassingSceneBuilder.Build` via `-executeMethod`) so
`StyleMeshes` regenerates from the current `ValidStyles` list (now both `Hair1Mesh`
and `DannyMesh`). **Lesson for next time a style is added or changed:** rebuild BOTH
the Title scene AND CityMassing -- the Adding-a-style checklist below already said
this, but it is easy to do one and not the other, and the failure mode (invisible
ONLY in the real game, fine everywhere else) is a confusing one to hit by surprise.

## Adding another style

1. Put the model in `Assets/CityX/Character/Hair/`.
2. Add its name to `CharacterHair.ValidStyles`, give it a short label in
   `LabelFor` (it has to fit a narrow button), and a yaw in `YawFor` if the
   model does not face +Z.
3. Add a case for it in `HairAssets.MeshFor`. A model file is baked with
   `BakedFromModel` (see `Hair1()`).
4. Rebuild the scenes (Title, and CityMassing). Place it as above if the
   automatic fit is not right. Colour needs nothing: it works on any style.

## Tests

- `HairPushTests` (EditMode): the pieces the hair is kept out of are the body's own
  torso, shoulder bar, neck column and upper arms; the hair's material is pushed;
  the shader holds as many pieces and boards as the code sends.
- `HairPushPlayTests` (PlayMode): a body wearing hair is pushed against until it goes,
  its pieces reach the shader where it stands with the shirt's room, the kick hair
  is rigid on the owner's fit, other players' copies are pushed too.
  `HairPushCapture` renders the kick hair over a T-shirt through the big movements and
  with the head tipped back, without and with the push (`hair-push-sheet.png`).
- `CharacterHairFitTests` (EditMode): the fit's maths, saved-vs-automatic
  precedence, the baked mesh's size and placement, every style having a label
  and a mesh, removed styles loading bald, and the colour (default, any colour,
  worn mesh only, kept while bald, opaque).
- `HairIconTests` (EditMode): every style has its picture, 128 px, none blank,
  no two the same, the bald one unlike every haired one.
- `CharacterSaveTests` (EditMode): hair colour round trip, old saves, repair.
- `TitleScreenWiringTests` (EditMode): every colour swatch is wired to a picker.
- `CharacterCreatorPlayTests` (PlayMode): Hair1 on the real head, each button
  selecting its style, the colour card appearing only with hair, every swatch
  dyeing the hair, the square reaching an arbitrary colour, saving a fit.
- `BeltLineupPlayTests`, `PlayerRedrawStarterPlayTests` (PlayMode):
  a saved colour on a figure on the belt; ReDraw opening on it and saving a new one.
- `TitleScreenCapture.CaptureHair1` writes front / side / back head close-ups to
  `Logs/CityShots/`; the `creator-hair` shot wears blue hair with the card open.

## Batch added 2026-10-01: animehair, chadhair, oldmanhair, spikex, swipecut

User-supplied models in `Assets/CityX/Character/Hair/` (`AnimeHair.glb` = the user's `animehair6.glb`, `ChadHair.glb`,
`OldManHair.glb`, `SpikeX.glb`, `SwipeCut.glb`), styles `animehair/chadhair/oldmanhair/spikex/swipecut`, labels
ANI/CHAD/OLD/SPIKE/SWIPE. All on the AUTOMATIC fit (nothing hand-tuned yet) -- place them with the Inspector gizmos + Save.

- **The button row now wraps**: 8 styles in one 184-unit row was ~19 units a button. `HairButtonRow` puts at most 4 per row
  (`PerRow`), `RowOffsetY`/`Rows` place further rows, and the hint label under it moves down by the extra rows. Both the
  title creator and the in-game redraw creator use it. Past ~8 styles this wants to be a picker.
- **Multi-primitive models bald the head**: `animehair` has TWO glTF primitives (an 11-vertex stub with material 0, the real
  hair with material 1). The hair renderer has one material and so drew only the stub. `HairAssets.Bake` now MERGES all
  sub-meshes into one. Delete a style's `*Mesh.asset` to re-bake it. Danny / Hair1 were baked before this change and
  have NOT been re-baked -- Danny's original "a couple of spikes" look may have been the same cause (not checked).
- `oldmanhair` really is side tufts with a bald top (renders that way); the other four sit on the head sensibly.
- Rebuilt BOTH Title and CityMassing scenes (the world player's `StyleMeshes` is baked at scene build -- see the Danny note above).

## Added 2026-10-02: idkneedswork, chadhair2

`IdkNeedsWork.glb` (the user's `idkneedswork.glb`) is style `idkneedswork`, button IDK. The user's `chadhair.glb` of this date is NOT byte-identical
to the `ChadHair.glb` added on 2026-10-01 (same name, different file), so it went in as its own style `chadhair2`, button CHAD2, and the old CHAD is untouched.
Both are on the automatic fit; tune by hand with the Inspector + Save. Both scenes (CityMassing, Title) were rebuilt. With 10 styles the creator row wraps to three rows.

## Added 2026-10-12: hyde

`Hyde.glb` (the owner's `HYDE.glb`) is style `hyde`, button HYD (a label must differ from the style name, `EveryStyleAfterNoneHasALabelAndAModel`). One mesh under one node (scale 1.45, lift 1.3 m),
2,706 vertices, no UVs or textures, 98 KB, so the usual `BakedFromModel` bake fits it with no special handling
(`HydeMesh.asset`). On the automatic fit; the owner places it by hand with the Inspector gizmos + Save, as before.
`TitleScreenCapture.RebuildAndCaptureHyde` shoots front / side / back close-ups (`Logs/CityShots/hair-hyde-*.png`).

- **The title rebuild keeps its backdrop now.** `TitleScreenBuilder` used to re-bake the row of buildings behind the logo on
  every rebuild, and every city-generation change rerolls the world seed, so adding a hair button would have changed the title
  picture (the owner asked for the title screen to be left as it is). It now reuses `UI/Title/TitleSkyline.asset` when it exists;
  the menu item **CityX/Rebake Title Skyline** throws it away and bakes a new one on purpose.
- With 11 styles the creator's hair buttons still fit in three rows of four.
- Tests: `CharacterHairFitTests` checks HYDE's baked size and that it lands on the crown (its mesh lookup used to load the bob cut
  whatever style it was asked for -- fixed); `TitleScreenWiringTests` checks every style has a creator button and a mesh, and that
  the backdrop is the kept one; `EquipmentReplicationGuardTests` checks the networked body has a mesh for every style, so other
  players never see a newer style as bald.

## Added 2026-11-03: kickhair

The owner's `kickhair.glb` (164,057 triangles) brought down to 9,000 by `CityX/SourceArt/KickHair/kickhair_reduce.py` (keeps the biggest piece: two specks floated a metre
below the head; Decimate Collapse). At 6,000 the strand grooves down the back melted away; at 9,000 the locks, the fringe and the curled tips hold. `KickHair.glb` is 174 KB, no
textures; style `kickhair`, button KICK, baked as usual. `TitleScreenCapture.RebuildAndCaptureKickHair` shoots `Logs/CityShots/hair-kick-*.png`. Both scenes and
`NetworkedPlayer.prefab` were rebuilt.

2026-11-04, owner: "there is a slit where you can see underneath the hair and the sky shows behind it, can you make it roll inward into the head". The hair is an open shell standing
up to 8 cm off the head, and a surface is drawn only from outside, so a look in under its edge went out through the far side. `kickhair_roll_in.py` carries every open edge on, curling
under and in, to end inside the head (the head's place comes from the owner's fit), and fills the three pinholes. 9,000 triangles to about 10,300. Its input is `KickHair-reduced.glb`.
`HairAssets.RebakeKickHair` bakes into the same asset, so nothing else needs rebuilding. `EveryOpenEdgeOfTheHairEndsInsideTheHead`. A fit moved far from the owner's numbers would need
the script run again. The model check's `--kind hat` budget does not suit hair; its holes are the openings left buried in the head. The rolling itself is
`CityX/SourceArt/Hair/hair_roll_in.py`, shared with the IDK hair below.

### The bob cut rolled in (2026-11-27)

Owner, of hobo4 wearing it, from under the chin: "make it so it goes inward edges so you can see the transparency when you view from the bottom ... there is a visible white line in between the hair and the skin". Hair1, the bob cut, stood off the head round its hem, and the sky showed through the gap. `SourceArt/Hair1/hair1_roll_in.py` rolls every open edge into the head as the kick hair's are (head from the owner's fit, 0, -2.3, 0.02), from `Hair1-original.glb`; then `HairAssets.RebakeHair1`. 1,211 triangles to 1,840; every open edge left ends inside the head (`EveryOpenEdgeOfTheHairEndsInsideTheHead`). It is everyone's bob cut, not only hobo4's. The look up under the edges is `hair_roll_in.render_from_below` now, shared; `HoboCapture` shoots each hobo from under the chin.

### The IDK hair rolled in (2026-11-16)

Owner, with the kick hair's fix as the model: "give this hairstyle the same treatment you gave the kick hairstyle where it goes inward in the spots that have visibility underneath",
marking the inside of the lowest side lock by the jaw and a spot on top. The IDK hair (1,602 triangles) has one open edge, round its underside. It hugs the head but runs under the
lowest side locks, which hang off the jaw, and stands 3 to 5 cm off the nape: from in front and a little below, the eye went in under a side lock and saw the shell's far side from
inside, which is not drawn. `SourceArt/IdkNeedsWork/idk_roll_in.py` rolls the edge into the head (the head's place from the owner's fit, 0, -2.26, 0.01 at 0.99). Its input is
`IdkNeedsWork-original.glb`, the model as it came; then `HairAssets.RebakeIdkNeedsWork`. Checked by casting rays at every face from all round the head, from well below it to above,
past the head and a neck: 119 faces showed their inside before, none after.

The same day, the back: "i did a bad trim, can you make the spikes in the middle look like more like the ones on the sides? you could also just copy them. just make it blend
smoothly", the good ones circled (the group on either side, the thin pair just off the middle), then "just make it look clean" and, of a first try at the good ones' size seen
from low behind, "that doesnt read as hair spikes ... make them bigger spikes in the back". Between them the hem only dipped 1 to 3 cm over 10 cm. The script cuts the band
straight down at each new corner and draws the hem down to three bigger spikes a side (5 to 6 cm wide, 9 to 10 cm long, sides curving in to a point: `STRETCHES`), ending on
the good spikes' own notches; the hair above the band does not move.

The curl under the back is built for the spikes: from each edge of a back spike it runs straight up the inside of the spike to the line through the notches, then straight
forward into the head (`curl_under_the_spikes`, `curl_end`). Rolled toward the head's centre as the kick hair's is, it hung from the spike edges and slid toward the middle,
and seen from below and behind it filled the gaps between the spikes with hair. Now each spike has hair inside it, the underside is closed at the notches, and the gaps stay
open. 2,201 triangles.

2026-11-04, owner: "when walking around and doing certain animations the hair pokes through the shirt in the back". Shortening the back was offered and refused ("option 1 changes the fitting"), so the kick hair **bent at the nape** until 2026-11-12: its lowest locks were weighted to follow the neck instead of the head (`HairBend`, a two-bone skinned mesh), so a head tipped back no longer drove their tips 30 cm into the back. It only roughly followed the body, and in the idle it swung those tips back out through the Giant Boomerang on the back. Replaced by the push below; the kick hair is rigid on the head again, like every style.

Its fit is the owner's, placed by hand (position 0, -2.27, 0; scale 1; 2026-11-04).

## Kept out of the shirt, every style (2026-11-12)

Owner, 2026-11-12: "is there a better fix for the shirt spikes stabbing through the shirt than them bending?" (three ways offered: this one, a hand trim, hair physics; "do 2 and maybe we will do 3 at some point later"). The hair's material (`Hair.mat`, the `_CITYX_HAIR` keyword) has its vertices **pushed out of the upper body** on the graphics card, every frame, in every pass that draws it (colour, depth, depth-normals for the outlines, shadows): `View/Shaders/CityXHairPush.hlsl`. The pieces are the body's own, as it is built (`FusedBodyShape.UpperBody`: the torso, the shoulder bar, the neck column, each arm to its elbow), posed as drawn, laid 6 mm over them (`HairPush.ShirtRoom`), so under a shirt, which is kept 8 to 12 mm off the body (with 3.5 cm the tips lay on the shirt as slivers). `CharacterHair` puts its body in `HairPush` while it is worn; before each frame the nearest eight bodies' pieces go to the shader as globals (40 round cones). Every style gets it, whatever the head does; other players' copies too, since every screen works it out from the bodies it draws. Nothing is cut, so no scalp shows. The head is not a piece: the Kick hair's rolled-in edges end inside it on purpose. It replaced the Kick hair's bend at the nape (above). It costs a loop over 40 cones per hair vertex per pass, on 10k-vertex styles.

The same pass tucks hair that comes out through a board slung on the back just inside the board (`docs/BOOMERANG.md`, "Hair under it on the back").

## Tucked into a high collar (2026-11-15)

Owner, 2026-11-15: "make it so the kick hair doesnt clip through the midnight coat after that, figure out what techniques would be best to visually attain a natural look because right now the back spikes are clipping through". The Midnight Coat's fur collar stands up round the lower head, centimetres off the body, so the push above (6 mm over the body) never reached it: the Kick hair's lowest locks went down behind the fur and their tips came out through the coat's back and shoulders.

What games do (searched): hide the hair under hats and helmets, or cut hairstyles that avoid the trouble ([Unreal answers](https://answers.unrealengine.com/questions/663952/view.html)); make the clothing bigger so it covers the hair; give hair colliders a little larger than what it must not pass ([Unreal forum, MetaHuman hair collision](https://forums.unrealengine.com/t/metahuman-hair-collision/1965394)); fix each hair-and-outfit pair by hand ([Vintage Story's clipfix](https://mods.vintagestory.at/clipfix)). Laying the locks over the collar was not possible here: they start inside the fur. So they are **tucked in, as real hair goes down inside a high collar**:

- A garment with a high collar says so (`SkinnedGarment.TucksHairUnderCollar`; only the Midnight Coat), and on going on reads its collar off its own mesh (`GarmentCollar`): the part skinned to the collar helper bone, its rim on the line up its middle at the height of its top behind the neck, given in that bone's frame so it moves with the collar. `HairPush.TuckUnder` sends it to the shader with the body's pieces; taking the coat off stops it. On other players' copies too (the coat is put on them the same way).
- The shader (`CityXHairTuck`, after the push out of the body) draws hair below the rim in to the neck's own line, easing in over 4 cm under the rim, so it disappears into the fur. Not in front of the throat, where the coat's collar opens. Near the rim the head's sphere keeps the hair on the scalp and out of the head, so the gap between head and fur stays filled and no scalp shows; from 6 cm under it lets go (the sphere reaches the shoulders there, which is not the head).
- **Only the wearer's own hair** (fixed the same day: "on the character select screen the hair is disappearing every couple seconds"): within 0.6 m of the neck's line across and 1 m below the rim, easing off over 10 cm more. At first "below the rim" had no edge, so it was half the world: as the coat wearer on the belt swayed in its idle, its tilted rim swept over the characters beside it and their hair was drawn in to its neck, a thin streak across the belt, and looked gone. `CharacterSelectCapture.RenderTheHairOverTimeAndThePencilsRedraw` shoots the row every 0.4 s with a coat wearer in the middle.
- **A collar higher at the sides than behind the head** (the Fur Hooded Parka, 2026-11-21: "small bits of the scalp visible on the back of the head") reads its rim straight behind the head (`SkinnedGarment.CollarRimHalfWidth`): read at its tips beside the head, the hair behind the head was drawn in above the fur. docs/FUR_HOODED_PARKA.md.
- Each wrong turn on the way, kept in the shader's comments: laid on the body the hair showed in the gap the coat opens under the collar as the shoulders turn; drawn to the nearest of torso, shoulder bar and neck, a lock beside the neck was stretched down through the coat's shoulder; left alone near the scalp, the curled nape locks still came out at a sprint.

`HairPushCapture.RenderThePushOverTheCoat` renders `hair-push-coat-sheet.png` (from behind through idle, head back, walk, walking back, sprint and a punch, without and with) and close shots from either side, in front and from above behind (`hair-push-coat-sheet-*.png`, each with an `-unpushed` twin). Tests: `GarmentCollarTests` (the rim from the mesh; the coat's round the lower head), `HairPushPlayTests.TheCoatsCollarTucksTheHairInOnTheBodyAndOnACopyAndTheShirtsDoesNot`, and `HairPushTests` (the shader's piece count and neck piece match the code's; every pass compiles).

## Added 2026-10-21: dreads

The owner's dreadlocks (701,603 triangles from Meshy) brought down in Blender to 5,983 (Decimate Collapse; 11 stray triangles below
the hair dropped and 4 small holes the reduction left filled; `tools/model_qa.py` clean apart from the texture coordinates hair never
uses). Exported as `Dreads.glb` (109 KB, no textures), style `dreads`, button DREAD, baked as usual (`DreadsMesh.asset`).

- **Its fit is saved, not automatic.** The automatic fit sizes a style on its outer width; dreads splay out wider than the cap they
  hang from, so the head came through them. The saved fit in `HairFits.asset` sizes it on the hollow inside: the largest ball that
  fits under the cap (0.214 m in the model) holds the 0.35 m head with 4% to spare (scale 1.7025). Retune by hand as usual.
- `TitleScreenCapture.RebuildAndCaptureDreads` shoots `Logs/CityShots/hair-dreads-*.png`. Test:
  `CharacterHairFitTests.TheDreadsHoldTheWholeHeadAndCoverTheCrown`. Both scenes and `NetworkedPlayer.prefab` were rebuilt.
- **The cap raised up under the locks (2026-11-21).** Owner, circling a thin white line on the top of the forehead under the parting: "make the
  hairstyle curl inward underneath and clip into the head slightly ... to hide the visible white bit that is a result of being able to see
  underneath the hairstyle". On the crown the locks stand 5 to 6 cm off the head and the cap lay just off the skin, so a look up from in front
  and below went over the forehead, under the locks and out the back to the sky. `HairScalp.RaiseUnderTheHair` (at the bake, `HairAssets.AddScalp`)
  raises each point of the cap to 2% of the head's radius under the nearest hair over it (the lowest in an 8 degree cone, so it never stands up
  between two locks, and at most 35% of the radius off the head), its edge tucked 2% into the head where hair is over it and rising over two
  rings: raised whole, its own rim stood off the forehead and the line came back under it. Looked at with `DreadsPartingCapture`
  (`Logs/CityShots/dreads-parting-*.png`, white behind, from in front and below, close as the creator shows it). Test:
  `HairScalpTests.UnderHairStandingOffTheCrownTheCapIsRaisedToItWithItsEdgeInTheHead`; the dreads' fit test now looks for the cap as far
  out as it may be raised.

## Added 2026-12-01: shanehair

The owner's `shanehair.fbx` (193,567 triangles, one piece, no UVs) brought down to 6,000 by `CityX/SourceArt/ShaneHair/shanehair_reduce.py` (Decimate Collapse;
10,000 looked the same in front, side and back renders, so the lower count). `ShaneHair.glb` is 120 KB, no textures; style `shanehair`, button SHANE, baked as usual
(`ShaneHairMesh.asset`), fringe to +Z so yaw 0. Its fit is saved, not automatic, as the dreads' is: the spikes stand tall over a smaller hollow, so the
automatic fit (sized on the outer width) left the crown showing. It is sized on the largest ball under the hair (0.228 m at (0, 0.67, -0.02) in the model; scale 1.58,
so the 0.35 m head has 3% to spare), in `HairFits.asset`; the owner then placed it by hand (2026-12-02: scale 1.45, 0.95 down), still over the whole crown; the swept fringe stands up off the forehead by design. `CharacterHairFitTests.TheShaneHairIsCutDownAndCoversTheCrown`. `TitleScreenCapture.CaptureShaneHair` shoots
`Logs/CityShots/hair-shane-*.png`. The title scene, its hair icons and CityMassing (with `NetworkedPlayer.prefab`) were rebuilt.
