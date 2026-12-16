# The Plastivore

Owner, 2026-12-08: "i kind of think they should have like a skinny mal nuirished look". 2026-12-15, with a photo of a very thin person from the side: "can
we make plastivore look slightly more detailed like a anorexic human being", then "not too detailed though try to maintain the cartoony graphics".

- **Our own body**, thinned toward its bones (the amounts the owner picked in December) and then shaped by what shows through: four ribs a side, the belly drawn in
  under their arch, collarbones, shoulder blades, a spine of seven knobs, hip bones, and knobs at the elbows, wrists and knees on limbs that are thinnest
  between them (`bones.py`: all of it, few and big). Same triangles, so clothes, cuts and blood go by it as on a human. Head, hands and feet are as they were.
- **The outline is the points', the shade a picture's.** The body's triangles are 2 cm across and a rib 4: lit by its points, the edge of the shade was a saw. So
  how the surface bends is in a picture (`CityXScales.hlsl`, as the lizard's scales are), with a darker line between the ribs and under their arch. Over the
  tops of the shoulders, where a row of the paint is too tall to draw on, the points carry it.
- **Colour** is whatever is painted on it; it starts as pink plastic.

`sh build.sh <work folder>` makes it again in under a minute. It has to be whenever `FusedBody.asset` changes: the file names our body's points by number
(`SpeciesDataTests` fails then).
