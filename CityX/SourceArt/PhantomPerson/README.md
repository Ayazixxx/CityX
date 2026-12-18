# The Phantom

The player's species (docs/PHANTOM.md has the owner's words, how the game draws it, and what other games do): our own body down to the waist,
and in place of the legs a tail that sweeps back and curls, one skin that comes apart into seven tongues, as a flame's.

- `tail.py` makes the tail and says which of our body's triangles go (the legs, the hips under the tail's top). Everything that shapes it is a
  table at its top: the tail's middle line, how thick it is along it (never wider than the trunk), where its tongues part, and one row for each
  tongue (where it ends, and how far its tip stands off or tucks in). The tail is one strip of skin per tongue, cut along the lines between
  them, so nothing of it lies over anything else of it: the game cuts the gaps between them, not the mesh.
- `game_data.py` writes it as the game reads a species (`Character/Resources/Species/PhantomBody.bytes`) and the colours it starts with
  (`PhantomPaint.bytes`).

`sh build.sh <work folder>` makes it again in a few seconds. `PhantomCapture` (-Graphics) renders it.
It has to be made again whenever `FusedBody.asset` changes: the file names our body's triangles by number (`PhantomTests` fails then).
