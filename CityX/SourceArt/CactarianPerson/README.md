# The Cactarian

Owner, 2026-12-17, with the Meshy "Prickly Guardian" (an old cactus armour concept, a top only): "take this cactus armor top and turn it intto a
whole playermodel made from cactus instead of stopping at the wrists and waist ... roughly the same or the same dimensions as the human but with
the spikes added on top of it an maybe some slight indent lines for the vertical naturally occuring lines on a cactus ... flowers on top of its
head, those we will add in the customization later ... remove the triangular eye holes as well just continue the pattern all round the head no
facial details, when you do place an eye or mouth the it eliminates the spikes it is covering." And: "remake it how you think it should be, again
using the model's concept as a guide not as an exact guide." Earlier (2026-12-16): "the spikes dont poke through clothes".

On the pictures, in order: "the spikes look crappy try copying the spikes exactly from the armor model" (thin three-sided needles in even stars);
"make spikes on his hands and parts of the body that have a lot of blank space like around the shoulders. maybe try adding single prong spikes
instead of clusters or some variation that fits better in some spots"; the hand's "a tad larger and more evenly distributed throughout the hand";
then circled gaps: the top of the thigh, under the head ("multiple in the lower part of the head"), the front of the shoulders, the elbows,
"more blank space on back of shoulders" (no line from the body's middle ends there: those are found straight from behind and from before).

- **Our own body, unmoved** (`CactarianTests`): everything worn fits as on a human. The ribs are a picture under the paint (`skin.py`, drawn with
  `../SpeciesTools/relief.py` as a human's lines are): a groove between two ribs, a shade darker, a pale cushion under each cluster. `ribs.py` says
  how many ribs run round the trunk, the head, an arm and a leg, and where a place is among them.
- **The spines** (`spines.py`) stand on the ribs' crests. A cluster is the armour's, read off it (its figure is 1.9 m, ours 2.6): a brown knob and
  five to seven thick round cones out of it like a burst, one of them 8 to 11 cm, the rest 4 to 7, a centimetre thick at the foot, dark there and
  pale at the tip. Cutting the armour's own clusters out and thinning them gave ragged shards, and measuring them spine by spine failed on the moss
  that greens them (told apart by colour, the spines came out cut short): so they are built to its recipe.
- **Where no cluster fits** there is something smaller: a tuft of three or four (the top and front of a shoulder, under the head), a single spine
  (the inside of an arm and a leg, under the arm, round the ankle, on top of a foot, and spread evenly over the back of a hand and its fingers).
  None on a palm or a sole. The rows run on through the elbows and the knees.
- **Under clothes**: every triangle of a spine on the body knows which of our skin's it stands on and is hidden with it (`BodyCover.CutParts`).
- **The head's spines** are a file of their own, each triangle naming its cluster: the game hangs them on the skull and leaves out the clusters
  under an eye, a nose or a mouth, and those in the box of whatever is worn on the head, all of them under a hood (`HeadSpines`, `SpineCover`).
- **Colours**: cactus green all over (the armour's texture's middle green), the spines' own in a strip of the paint no skin uses. No black lines
  are drawn round the spines: they are finer than two lines.
- **Not made yet**: the flowers (the owner: in the customization, later), and anything it can do (abilities are paused).

`sh build.sh <work folder>` makes it again in about a minute. `CactarianCapture` (-Graphics) renders it.
It has to be made again whenever `FusedBody.asset` changes: the file names our body's triangles by number (`SpeciesDataTests` fails then).
