# Species

What a character is: chosen on the creator's SPECIES page, kept in its save, shown to every other player. It changes the body only: nobody is
faster, tougher or stronger for it. The owner's thoughts on benefits, downsides and starter factions are in `GAME_DESIGN.md`, not built.

Owner, 2026-12-15: "make the species select in the creator with the lizard people, humans, and plastivores. leave the rest as coming soon", and the
same day a robot: "our playermodel but the joints and limbs are connected with robotics ... defaulted as metallic and shiny."

| Species | What is different | Before anybody paints it |
|---|---|---|
| Human | nothing: the body as it is built | plain white |
| Lizard person | pointed fingertips, a tail with eight bones, scales under the paint | green, a pale belly |
| Plastivore | the same body thinned (`GauntSkin`, as the enemies are) | pink plastic |
| Robot | smooth shells and joints round a thin dark core, our own hands | shiny bare metal, darker joints |
| Cyclops, angel, demon | greyed in the list: COMING SOON | |

None comes with a face: the player gives it a premade mouth (`FACE_PARTS.md`; the grin is for humans and lizard people only), or draws one, as on a human.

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
- **The files** are `Character/Resources/Species`, made by `SourceArt/LizardPerson` and `SourceArt/RobotPerson` (their READMEs). They name our body's points and
  triangles by number: after a change to `FusedBody.asset` both have to be made again, or the game says so and shows a human.
- **Scales** are in the body's shader (`CityXScales.hlsl`, keyword `_CITYX_SCALES`), over any paint. `LizardScales.mat` keeps that version of the shader in
  the built game; its other keywords must stay `PlayerSkin.mat`'s.
- **The tail** (`TailSway`, `TailSwing`, `HangingChain`) lags behind turns and steps and is kept off the floor. Nothing of it is sent.

## In the creator

`CharacterCreator.SetSpecies` changes the body in whatever pose it stands. **What has been drawn stays**; only what nobody has painted takes the new species'
colours (`BodyPaint.StandOn`), in the undo history too. The eraser brings the species' own colours back. The brush, bucket and select tool work on
the tail, the shells and the joints.

ReDraw has no SPECIES page: what somebody is was settled when they were made (my choice; the owner has not been asked).

## Not done

- A robot bleeds like everybody else.
- No species has anything of its own but its looks.
- Nobody in the city is a lizard person or a robot.
