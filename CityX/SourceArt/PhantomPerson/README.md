# The Phantom

The player's species (docs/PHANTOM.md has the owner's words, how the game draws it, and what other games do): our own body down to the waist,
and in place of the legs a tail that sweeps back and curls, wisps leaving it all the way down.

- `tail.py` makes the tail and its wisps and says which of our body's triangles go (the legs, the hips under the tail's top). Everything that
  shapes it is a table at its top: the tail's middle line, how thick it is along it, how far out the wisps may stand (never wider than the
  trunk), and one row for each wisp.
- `game_data.py` writes it as the game reads a species (`Character/Resources/Species/PhantomBody.bytes`) and the colours it starts with
  (`PhantomPaint.bytes`).

`sh build.sh <work folder>` makes it again in a few seconds. `PhantomCapture` (-Graphics) renders it.
It has to be made again whenever `FusedBody.asset` changes: the file names our body's triangles by number (`PhantomTests` fails then).
