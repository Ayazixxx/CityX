# The Beast

Owner, 2026-12-17, with a picture of the Beast Titan and of an old fur armour concept: "a furry playermodel that looks something like the beast
titan but the hairless bit on the tummy should be the same size as the reptile's different colored scaled on its tummy ... I like the fuzziness
of the body try to recreate that look except for on the face, tummy, hands, and feet. maybe make the ab and chest imprints from the human on the
hairless tummy bit. I think later we will add different versions of the hair pattern and allow it to be fully covered in hair like the old fur
armor concept."

- **Our own body, unmoved** (`BeastTests`): everything worn fits as on a human.
- **Where the coat is** (`coat.py`): all of the body but the belly (the lizard's own patch, `../SpeciesTools/belly.py`), the hands and the feet;
  all of the head but the face. Another hair pattern is another `coat.py`.
- **The locks** (`fur.py`): some 900 on the body and 350 on the head, a hand's width apart, each a blunt curl a few centimetres thick. Every one
  faces the way the skin under it does, so the coat is lit as one mass and the game's black lines find no fold between two locks, only the coat's
  ragged outline. Each on the body knows which of our skin's triangles it stands on and is hidden with it under clothes; the head's are left
  out under a hat or a face part, as a Cactarian's spines are (`HeadSpines`). A lock wears the paint of the skin at its foot.
- **Under the paint** (`skin.py`): the coat a fleece of small clumps with dark creases between them, and on the bare belly the lines of a human's
  chest and belly (`../HumanSkin/lines.py`, drawn by `../SpeciesTools/drawn_lines.py`).
- **Colours**: a dark brown coat, paler grey-brown where it is bare.
- **Not made yet**: other hair patterns and the fully furred one (the owner: later), and anything it can do (abilities are paused).

What other games do for fur in a cel look (looked up 2026-12-17, on the owner's "research how to make furry looking models in cel shaded video
games"): the usual fur is SHELLS, the skin drawn again and again a little further out, each layer cut by noise, with FINS along the outline; it
costs a layer of the whole body each time, and seen edge-on the layers show. For a drawn look the advice is the opposite of detail: keep the
inside plain and put the fur in the OUTLINE, with shaped tufts of geometry and a mask saying where there is fur. That is what this is: tufts
for the outline, a picture for the inside. Sources: [Lengyel et al., real-time fur over arbitrary surfaces](https://www.hhoppe.com/fur.pdf),
[NVIDIA, fur with shells and fins](https://developer.download.nvidia.com/SDK/10.5/direct3d/Source/Fur/doc/FurShellsAndFins.pdf),
[Blender Studio, cartoon character shading](https://studio.blender.org/blog/cartoon-character-shading-with-geometry-nodes),
[UnityFurURP (shell, fin and polygon fur)](https://github.com/hecomi/UnityFurURP).

`sh build.sh <work folder>` makes it again in a minute or two. `BeastCapture` (-Graphics) renders it.
It has to be made again whenever `FusedBody.asset` changes: the file names our body's triangles by number (`SpeciesDataTests` fails then).
