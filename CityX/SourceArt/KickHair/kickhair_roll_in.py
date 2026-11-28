# THE KICK HAIRSTYLE'S EDGES ROLLED INTO THE HEAD (owner, 2026-11-04: "there is a slit where you can see underneath the hair and the sky shows behind it, can you make it
# roll inward into the head"). The hair is one open shell standing up to 8 cm off the head, and a surface is only drawn from outside: looking in under its edge, through the
# gap, you saw through the far side of the shell to the sky. Every open edge is carried on, curling under and in, to end inside the head, so there is no way in under it.
# The head is where the owner's fit puts it (position 0, -2.27, 0, scale 1): in the model, a sphere round (0, 2.27, 0), radius 0.35, in glTF's axes.
# Run it on KickHair-reduced.glb (kickhair_reduce.py's output), never on its own output: then CityX.UIEditor.HairAssets.RebakeKickHair.
#   blender --background --factory-startup --python kickhair_roll_in.py -- KickHair-reduced.glb ../../Assets/CityX/Character/Hair/KickHair.glb [--render <folder>]
import os
import sys

from mathutils import Vector

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Hair"))
import hair_roll_in  # noqa: E402 (SourceArt/Hair: the rolling shared with the other hairstyles)

args = sys.argv[sys.argv.index("--") + 1:]
source, out = args[0], args[1]
render_folder = args[args.index("--render") + 1] if "--render" in args else None

HEAD = Vector((0.0, 0.0, 2.27))   # Blender's axes: glTF's y is its z
HEAD_RADIUS = 0.35

hair = hair_roll_in.load(source)
hair_roll_in.roll_in(hair, HEAD, HEAD_RADIUS)
hair_roll_in.export(out)

if render_folder:
    hair_roll_in.render_from_below(hair, HEAD, HEAD_RADIUS, render_folder, "kick-roll")
