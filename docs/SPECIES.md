# Species

What a character is: chosen on the creator's SPECIES page, kept in its save, shown to every other player. It changes the body only: nobody is
faster, tougher or stronger for it. The owner's thoughts on benefits, downsides and starter factions are in `GAME_DESIGN.md`, not built.

Owner, 2026-12-15: "make the species select in the creator with the lizard people, humans, and plastivores. leave the rest as coming soon", and the
same day a robot: "our playermodel but the joints and limbs are connected with robotics ... defaulted as metallic and shiny." Then a cyclops: an eyeball for a head, on a body of bare meat.

| Species | What is different | Before anybody paints it |
|---|---|---|
| Human | nothing: the body as it is built | plain white |
| Lizard person | pointed fingertips, a tail with eight bones, scales under the paint | green, a pale belly |
| Plastivore | the same body starved to its bones: ribs, a drawn in belly, a knobbly spine, elbows and knees (the enemies wear it too) | pink plastic |
| Robot | smooth shells and joints round a thin dark core, our own hands | shiny bare metal, darker joints |
| Cyclops | an eyeball for a head, held by veins; bare muscles, slimy | red all over, a white eye, its iris blue or the colour picked |
| Angel, demon | greyed in the list: COMING SOON | |

A cyclops's head is all eye: no mouth and no other eyes fit it. None of the others comes with a face: the player gives it premade eyes and a mouth (`FACE_PARTS.md`; the grin is for humans and lizard people only), or draws one, as on a human.

## How it works

- **The list** is `Core/Species.All`. A save holds the key (`CharacterSave.Species`); one from before there were species, or with a key nobody knows, is
  human. The server passes on only a species that can be played (`NetworkedPlayerIdentity.AppearanceIsSane`).
- **`SpeciesBody.Wear(body, species)`** puts it on: the body played, another player's copy, the figures on the belt, the creator's. It swaps the skin's
  mesh for the species' one and grows its **parts** (the tail; the robot's shells and joints) as a second skinned mesh beside it, `SpeciesParts`.
  Whoever paints, cuts, burns or hides "the body's surface" goes by `BodySurface`, which counts the parts in.
- **The same triangles.** A species' skin has our body's triangles in our body's order, only its points are moved. So the masks by which clothes hide the
  skin hold for every species. Each triangle of the robot's shells knows which of the skin's it lies by and goes with it (`BodyCover.CutParts`).
- **Whoever keeps the whole skin by** (what clothes cut, a cape, the cloak) is told when it changes: `IKeepsWholeSkin`. A cape and a pack's straps
  are fitted to the human shape on a robot (`SpeciesBody.ShapeOf`): its own skin is only the core.
- **The files** are `Character/Resources/Species`, made by `SourceArt/LizardPerson`, `RobotPerson` and `CyclopsPerson` (their READMEs). They name our body's points and
  triangles by number: after a change to `FusedBody.asset` all three have to be made again, or the game says so and shows a human.
- **Scales, and a cyclops's slimy meat,** are in the body's shader (`CityXScales.hlsl`, keyword `_CITYX_SCALES`), over any paint: one picture each, whose
  alpha says how dry it is. Where it is wet the shader lays two glints on as paint before the light, so they are dark in the dark. `LizardScales.mat` keeps that version of the shader in
  the built game; its other keywords must stay `PlayerSkin.mat`'s.
- **The tail** (`TailSway`, `TailSwing`, `HangingChain`) lags behind turns and steps and is kept off the floor. Nothing of it is sent.
- **The eyeball** (`EyeBall` on the head's object, `EyeTurn`) turns to where the player looks: from the eye to what the crosshair is on, at any angle to
  the body. Only the veins stop it: looking down, the iris halts just above them while the camera goes on (owner: "it just stops there"). They lie on
  the ball from under it, where the neck hides them, and never turn with it (in the game's poses the head sits 7 cm further back than in the model, so
  they follow the ball's middle, not the neck). `PlayerGaze` reads the look and tells other players' copies. In the creator and on the belt nobody looks out
  of it, so it looks ahead; dead, it stays as it was. The veins are drawn without the game's black lines, which were wider than they are.

## In the creator

`CharacterCreator.SetSpecies` changes the body in whatever pose it stands. **What has been drawn stays**; only what nobody has painted takes the new species'
colours (`BodyPaint.StandOn`), in the undo history too. The eraser brings the species' own colours back. The brush, bucket and select tool work on
the tail, the shells and the joints.

**The lizard's belly and the bucket** (owner, 2026-12-16: "have whatever color you put as the tummy gradient blend into whatever color you select as the outer
scales color", "make the gradient fade distance the same as it is now ..., no longer or shorter"; `BodyPaint.Belly.cs`). The belly and the scales are two patches:
a fill of one stops at the other, even when both are one colour, and mixes the fade between them again from the two colours there are now.
`LizardBelly.bytes` (made by `game_data.py` with the paint) says how far each place is belly, which is what the green and the pale were mixed by, so the fade is as wide as
it was. The finish fades with the colour. The tail's underside is a patch of its own with its own fade: what is poured on the belly goes on it too (owner: "yes fill the tail strip too"), what
is poured on it stays there. What is drawn over the fade is filled flat, as anywhere.
The select tool still picks one colour only, so a picked belly is without its fade. Tests: `BellyBucketTests`,
`SpeciesPlayTests.TheBucketFillsALizardsBellyAndItsScalesAndMixesTheFadeBetweenThem`; pictures: `SpeciesCapture.RenderTheLizardsBellyPoured`.

ReDraw has no SPECIES page: what somebody is was settled when they were made (my choice; the owner has not been asked).

## Not done

- A robot bleeds like everybody else.
- No species has anything of its own but its looks.
- Nobody in the city is a lizard person, a robot or a cyclops.
- A cyclops's iris is blue until its player picks another colour on the FACE tab's EYES page (PUPIL COLOUR, `FACE_PARTS.md`).
- A cyclops can have hair or a beard, as anybody can; nothing was made to suit it.
