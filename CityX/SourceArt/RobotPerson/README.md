# The robot

Owner, 2026-12-15: "a smooth playermodel but with the same joints at the elbows, shoulders, and knees, as the images attached. also the ankle and
the thigh to pelvis connected bit looks good as well. I like the way the neck is connected too ... no need for the additional details ... make it
defaulted as metallic and shiny." The pictures were of the Meshy "Blue Eyed Steel Guardian"; nothing of it is used, only looked at.

- **Our own body's shape** in 123 smooth pieces: a shell for each part of a limb and the trunk, and the joints between them (a ball and its cup at
  the shoulder and the hip, a hinge drum at the elbow, two arms round a drum and a cap over it at the knee, a ball in a fork at the ankle, rings
  up the neck). Each piece is stiff on one bone, so nothing stretches when it bends; only the neck bends and the knee cap rides half way.
- **Our skin is still there, drawn in to a thin dark core** inside the shells. It keeps its triangles and their order, so everything that cuts,
  hides or bleeds goes by it as on a human. The hands are our own, untouched.
- **Under clothes**: every triangle of a shell knows which of our skin's it lies by and is hidden with it (`BodyCover.CutParts`).
- **Paint**: the shells lie where our skin's paint is, the joints in rows of the paint no skin uses. All of it can be painted.

`sh build.sh <work folder>` makes it again in under a minute: `solids.py` (the shapes pieces are made of), `build.py` (the pieces and the core),
`game_data.py` (`RobotBody.bytes`, `RobotPaint.bytes`), `shots.py` (pictures of it posed).

It has to be made again whenever `FusedBody.asset` changes: the file names our body's points and triangles by number (`SpeciesDataTests` fails then).
