# THE BOB CUT'S EDGES ROLLED INTO THE HEAD (owner, 2026-11-27, of hobo4 wearing it, seen from under the chin: "make it so it goes inward edges so you can see
# the transparency when you view from the bottom. in the image attached you will see there is a visible white line in between the hair and the skin"). The bob
# is one open shell standing off the head round its hem; a surface is drawn only from outside, so a look up under the hem went out through the far side of the
# shell and showed the sky as a line between the hair and the skin. Rolled into the head as the kick hair's and the IDK hair's were (SourceArt/Hair/hair_roll_in.py).
#
# The head is where the owner's fit puts it (position ~0, -2.3, 0.0202, scale 1): in the model, a sphere round the head bone's origin, radius 0.35.
# Blender's axes are glTF's x, -z, y. The glTF node's 1.41x and 1.3 m lift are applied on load, as HairAssets' bake applies them.
# Run it on Hair1-original.glb (the model as it came), never on its own output: then CityX.UIEditor.HairAssets.RebakeHair1.
#   blender --background --factory-startup --python hair1_roll_in.py -- Hair1-original.glb ../../Assets/CityX/Character/Hair/Hair1.glb [--render <folder>]
import os
import sys

from mathutils import Vector

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Hair"))
import hair_roll_in  # noqa: E402

args = sys.argv[sys.argv.index("--") + 1:]
source, out = args[0], args[1]
render_folder = args[args.index("--render") + 1] if "--render" in args else None

FIT_POSITION = (-0.000007425706, -2.3, 0.02020046)   # HairFits.asset, hair1 (glTF's axes, which are the head bone's)
FIT_SCALE = 1.0
HEAD_RADIUS = 0.35                                   # FusedBodyShape.HeadRadius
HEAD = Vector((-FIT_POSITION[0] / FIT_SCALE, FIT_POSITION[2] / FIT_SCALE, -FIT_POSITION[1] / FIT_SCALE))

hair = hair_roll_in.load(source)
if render_folder:
    hair_roll_in.render_from_below(hair, HEAD, HEAD_RADIUS, render_folder, "hair1-before")
    hair = hair_roll_in.load(source)
hair_roll_in.roll_in(hair, HEAD, HEAD_RADIUS)
hair_roll_in.export(out)
if render_folder:
    hair_roll_in.render_from_below(hair, HEAD, HEAD_RADIUS, render_folder, "hair1-after")
