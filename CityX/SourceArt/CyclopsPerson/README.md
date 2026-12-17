# The cyclops

Owner, 2026-12-15: "the cyclops's head is an eyeball, the body is fleshy but not all skinny like the eyeball head image attached it is normal
playermodel proportions but it is fleshy like meat from mortal kombat. i want the eyeball to be able to rotate freely and turn and face or look in
the direction of wherever the player is looking." Then, on the pictures: less realistic and more cartoony; no tan, "all a shade of red"; "some
little veins at the bottom of the eyeball connecting the head and the eyeball"; "make the meat have a shine too it like its slimey"; "have the
veins stay in place"; "make it so the pupil never goes under the veins it just stops there".

- **Our own body**, its points moved in and out by up to a centimetre where 50 big muscles are (`muscles.py`: each is a name, how far it stands out,
  and the lines it runs between). Same triangles, so clothes, cuts and blood go by it as on a human.
- **The eyeball is our own round head**, white, with an iris the game sets on its front (`Iris`, `EyeBall`). It turns about its middle, so it never
  leaves the neck.
- **The veins** are a mesh of their own, lying on the ball from under it, where the neck hides them (owner: "connected to the eyeball not hovering and
  not going through it"). They "thin out towards the ends" (owner),
  to a point. `EyeBall` keeps them at the ball's middle and turned as the neck is: the ball turns under them. They climb 45 degrees up from the bottom (`eye.py`, `TOP`);
  the eye, looking down, stops with the whole iris above them (`EyeTurn.NearestUnder`, 80 degrees; `CyclopsTests` holds the two together).
- **The slime** is two glints the shader hangs on the eye that looks, not on a lamp (`CityXScales.hlsl`): one on every muscle wherever it stands.
- **Colour**: flat red in the paint, so the player can paint over it; the dark lines between the muscles are in the flesh picture, under the paint.

`sh build.sh <work folder>` makes it again in about three minutes: `flesh.py` (which muscle every place is on), by `../SpeciesTools/places.py`, where a place on the body is and how one is written (a human.s lines use it too), `meat.py` (the skin, the colours, the
slime), `eye.py` (veins, and the iris, whose strokes are in `iris.py`: the premade eyes' detailed pupil, `../Eyes/iris_pupil.py`, is drawn with them too), `game_data.py` (what the game reads), `shots.py` (pictures of it in Blender).

It has to be made again whenever `FusedBody.asset` changes: the file names our body's points and triangles by number (`SpeciesDataTests` fails then).
