# EATING, headless:
#   blender --background --factory-startup --python eat_build.py -- [--render <out_dir>] [--export <json path>]
# Builds the body rig, loads the solver and the pose helpers, puts a plain stick in the right hand as the game holds what is eaten, bakes eat.py, writes a sheet of check
# renders and the JSON BakedMotion reads (the game's copy is Character/Resources/Eat/EatMotion.json).
import math
import os
import sys

import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
SOURCE_ART = os.path.dirname(HERE)
OCTASLASH = os.path.join(SOURCE_ART, "Octaslash")
args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []


def run(path):
    exec(compile(open(path).read(), path, "exec"), globals())


bpy.ops.wm.read_factory_settings(use_empty=True)
run(os.path.join(OCTASLASH, "octaslash_rig.py"))
run(os.path.join(SOURCE_ART, "game_frames.py"))

# What is eaten in the right hand bone's frame (EatenThing.cs: keep in step): its held end at its own origin, +Y to the end that is bitten, up out of the fist along
# the thumb's side.
EAT_HOLD = u_trs((0.10, -0.075, -0.09), u_look((0.0, -1.0, 0.0), (0.0, 0.0, 1.0)))

OCTASLASH_NO_BAKE = True
for script in ((OCTASLASH, "octaslash_pose.py"), (SOURCE_ART, "planted_feet.py"), (SOURCE_ART, "FistCombo", "fist_pose.py"), (SOURCE_ART, "wrist_turn.py"),
               (SOURCE_ART, "head_carry.py"), (SOURCE_ART, "standing_clips.py"), (HERE, "eat.py")):
    run(os.path.join(*script))
SPANS = bake_eating()
if SWORD in bpy.data.objects:
    bpy.data.objects[SWORD].hide_render = True

if "--export" in args:
    EXPORT_PATH = args[args.index("--export") + 1]
    EXPORT_SEGMENTS = tuple(SPANS)
    run(os.path.join(OCTASLASH, "octaslash_export.py"))

if "--render" in args:
    run(os.path.join(SOURCE_ART, "clip_sheet.py"))

    def add_stick(length):
        r = 0.02
        corners = [(x, y, z) for y in (0.0, length) for x, z in ((-r, -r), (r, -r), (r, r), (-r, r))]
        mesh = bpy.data.meshes.new("Stick")
        mesh.from_pydata([TO_BLENDER.to_3x3() @ Vector(c) for c in corners], [],
                         [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)])
        colour = bpy.data.materials.new("Stick")
        colour.diffuse_color = (0.95, 0.35, 0.2, 1.0)
        mesh.materials.append(colour)
        ob = bpy.data.objects.new("Stick", mesh)
        bpy.context.scene.collection.objects.link(ob)
        bpy.context.scene.frame_set(0)
        ob.parent = rig
        ob.parent_type = "BONE"
        ob.parent_bone = "hand_r"
        return ob

    STICKS = [add_stick(length) for length in LENGTHS]

    def show(_, seconds):
        bitten = (0.13, 0.64, 1.12, 1.5)                  # in the hand, then shorter by each bite, then gone
        D = rig.pose.bones["hand_r"]
        for i, stick in enumerate(STICKS):
            stick.hide_render = not bitten[i] <= seconds < bitten[i + 1]
            stick.matrix_world = rig.matrix_world @ D.matrix @ D.bone.matrix_local.inverted() @ rig.matrix_world.inverted() @ in_blender(HAND_REST @ EAT_HOLD)

    render_sheets(SPANS, (0.0, 0.16, 0.3, 0.44, 0.6, 0.76, 0.92, 1.08, 1.24, 1.46, 1.7, 2.0), args[args.index("--render") + 1], show)
